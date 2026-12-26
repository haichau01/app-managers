using AppManagers.Shared.Common;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace AppManagers.UnitTests.Rental;

/// <summary>Công thức hoá đơn phòng, lấy từ ví dụ mục 17.6 (PNT01, PNT02, PNT03, PNT06).</summary>
public sealed class BillingRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 3, 0, 0, TimeSpan.Zero);
    private static readonly BillingPeriod December = BillingPeriod.Of(new DateOnly(2026, 12, 1));
    private static readonly MeterInput NotRead = new(null, null, null);

    // PNT01
    [Fact]
    public void FullMonthMatchesExampleOne()
    {
        var bill = NewBill(NewLease(new DateOnly(2026, 11, 1)), From(1_250m, 85m), Input(1_370m), Input(91.5m));

        Assert.Equal([2_500_000, 420_000, 97_500, 50_000, 20_000, 100_000], bill.Lines.Select(line => line.LineAmount));
        Assert.Equal([31m, 120m, 6.5m, 1m, 1m, 1m], bill.Lines.Select(line => line.Quantity));
        Assert.Equal(3_187_500, bill.TotalAmount);
    }

    // PNT02: vào giữa tháng vẫn đủ tiền phòng một tháng; phí dịch vụ không chia ngày
    [Fact]
    public void MovingInDuringTheMonthMatchesExampleTwo()
    {
        var bill = NewBill(NewLease(new DateOnly(2026, 12, 10)), From(2_000m, 50m), Input(2_080m), Input(54m));

        Assert.Equal([2_500_000, 280_000, 60_000, 50_000, 20_000, 100_000], bill.Lines.Select(line => line.LineAmount));
        Assert.Equal(31m, bill.Lines[0].Quantity);
        Assert.Equal(3_010_000, bill.TotalAmount);
    }

    // PNT06
    [Theory]
    [InlineData("PerCubicMeter", 15_000, 97_500)]
    [InlineData("PerPerson", 100_000, 300_000)]
    [InlineData("PerRoom", 150_000, 150_000)]
    public void ThreeWaterPricingsMatchExampleFive(string waterPricing, long waterPrice, long expected)
    {
        var pricing = Enum.Parse<WaterPricing>(waterPricing);
        var lease = NewLease(new DateOnly(2026, 11, 1), occupantCount: 3);

        var bill = NewBill(lease, From(0, 85m), Input(0), Input(91.5m), NewProperty(pricing, waterPrice));

        Assert.Equal(expected, bill.Lines.Single(line => line.Kind == BillLineKind.Water).LineAmount);
    }

    // PNT03
    [Fact]
    public void ReplacedMeterCountsBothMeters()
    {
        var bill = NewBill(NewLease(new DateOnly(2026, 11, 1)), From(9_950m, 0), new MeterInput(35m, 9_990m, 0m), Input(0));

        var electricity = bill.Lines.Single(line => line.Kind == BillLineKind.Electricity);
        Assert.Equal(75m, electricity.Quantity);
        Assert.Equal(262_500, electricity.LineAmount);
    }

    [Fact]
    public void ReadingBelowThePreviousOneIsRejected()
    {
        AssertDecreased(Input(1_249.9m), Input(85m));
        AssertDecreased(Input(1_250m), Input(84.9m));
        AssertDecreased(new MeterInput(35m, 1_249.9m, 0m), Input(85m));
        AssertDecreased(new MeterInput(35m, 1_260m, 35.1m), Input(85m));

        static void AssertDecreased(MeterInput electricity, MeterInput water) => AssertCode(
            BillingErrors.MeterReadingDecreasedCode,
            () => NewBill(NewLease(new DateOnly(2026, 11, 1)), From(1_250m, 85m), electricity, water));
    }

    [Fact]
    public void RoomWithoutVehicleHasNoParkingLine()
    {
        var bill = NewBill(NewLease(new DateOnly(2026, 11, 1), vehicleCount: 0), From(0, 0), Input(0), Input(0));

        Assert.DoesNotContain(bill.Lines, line => line.Description == "Giữ xe");
    }

    // 17.3 bước 2: gửi lại cùng danh sách thì tổng như cũ
    [Fact]
    public void AdjustmentsReplaceEachOtherAndNeverMakeTheTotalNegative()
    {
        var bill = NewBill(NewLease(new DateOnly(2026, 11, 1)), From(1_250m, 85m), Input(1_370m), Input(91.5m));
        BillAdjustment[] adjustments = [BillAdjustment.CreateAddition(" Sửa khoá ", 200_000), BillAdjustment.CreateDeduction("Bớt", 87_500)];

        bill.SetAdjustments(adjustments, paidAmount: 3_300_000, Now);
        bill.SetAdjustments(adjustments, paidAmount: 3_300_000, Now);

        Assert.Equal(3_300_000, bill.TotalAmount);
        Assert.Equal("Sửa khoá", bill.Adjustments[0].Description);
        AssertCode(BillingErrors.NegativeTotalCode, () => bill.SetAdjustments([BillAdjustment.CreateDeduction("Bớt", 3_187_501)], paidAmount: 0, Now));
        AssertCode(BillingErrors.InvalidAdjustmentCode, () => BillAdjustment.CreateAddition("", 1));
        AssertCode(BillingErrors.InvalidAdjustmentCode, () => BillAdjustment.CreateDeduction("Bớt", 0));
    }

    // Huỷ hoá đơn tháng 11 rồi sửa ngày vào thành 05/12: tháng 12 tính từ chỉ số lúc vào, không từ lần chốt tháng 11 còn sót
    [Fact]
    public void ReadingsBeforeTheMoveInMonthAreIgnored()
    {
        var lease = NewLease(new DateOnly(2026, 12, 5));
        var moveIn = MeterReading.CreateMoveIn(lease, WaterPricing.PerRoom, 1_000m, water: null, Now);
        var november = MeterReading.CreatePeriodic(
            lease, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), WaterPricing.PerRoom, Input(900m), NotRead, Now);

        Assert.Same(moveIn, MonthlyReading.PreviousOf(December, [november, moveIn]));
        Assert.Same(moveIn, MonthlyReading.PreviousOf(BillingPeriod.Of(new DateOnly(2026, 10, 1)), [november, moveIn]));
    }

    [Fact]
    public void CancelledBillCannotChange()
    {
        var bill = NewBill(NewLease(new DateOnly(2026, 11, 1)), From(0, 0), Input(0), Input(0));

        bill.Cancel(1, "Nhập sai số", paidAmount: 0, Now);

        AssertCode(BillingErrors.AlreadyCancelledCode, () => bill.Cancel(1, "Lần nữa", paidAmount: 0, Now));
        AssertCode(BillingErrors.AlreadyCancelledCode, () => bill.SetAdjustments([], paidAmount: 0, Now));
    }

    // 17.5 quy tắc 15, mục 17.9: phần đã thu không được vượt tổng
    [Fact]
    public void PaidBillCannotBeCancelledNorDropBelowThePaidAmount()
    {
        var bill = NewBill(NewLease(new DateOnly(2026, 11, 1)), From(1_250m, 85m), Input(1_370m), Input(91.5m));

        AssertCode(BillingErrors.BillHasPaymentsCode, () => bill.Cancel(1, "Nhập sai số", paidAmount: 1, Now));
        AssertCode(
            BillingErrors.TotalBelowPaidCode,
            () => bill.SetAdjustments([BillAdjustment.CreateDeduction("Bớt", 87_501)], paidAmount: 3_100_000, Now));
        Assert.Equal(BillStatus.Active, bill.Status);
    }

    // Ví dụ 4 (PNT04): nợ tháng 12 trả trước, rồi mới tới tháng 1
    [Theory]
    [InlineData(1_000_000, new long[] { 1_000_000 }, "Thu hoá đơn T12 phòng 101")]
    [InlineData(1_187_500, new long[] { 1_187_500 }, "Thu hoá đơn T12 phòng 101")]
    [InlineData(1_187_501, new long[] { 1_187_500, 1 }, "Thu hoá đơn T12–T01 phòng 101")]
    [InlineData(4_187_500, new long[] { 1_187_500, 3_000_000 }, "Thu hoá đơn T12–T01 phòng 101")]
    public void RentReceiptPaysTheOldestBillFirst(long amount, long[] expected, string description)
    {
        var receipt = NewRentReceipt(amount, ExampleFourDebts);

        Assert.Equal(expected, receipt.BillAllocations.Select(allocation => allocation.Amount));
        Assert.Equal(description, receipt.Description);
    }

    [Fact]
    public void RentReceiptNeverExceedsTheDebt()
    {
        AssertCode(BillingErrors.DebtExceededCode, () => NewRentReceipt(4_187_501, ExampleFourDebts));
        AssertCode(BillingErrors.DebtExceededCode, () => NewRentReceipt(1));
        AssertCode(CashbookErrors.InvalidAmountCode, () => NewRentReceipt(0, ExampleFourDebts));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("12/2026")]
    [InlineData("2026-13")]
    [InlineData("2027-01")]
    public void PeriodIsAMonthThatHasStarted(string? text) =>
        AssertCode(BillingErrors.InvalidPeriodCode, () => BillingPeriod.Parse(text, new DateOnly(2026, 12, 31)));

    private static readonly BillDebt[] ExampleFourDebts =
        [new(2, new DateOnly(2027, 1, 1), 3_000_000), new(1, new DateOnly(2026, 12, 1), 1_187_500)];

    private static FundEntry NewRentReceipt(long amount, params BillDebt[] debts) =>
        FundEntry.CreateRentReceipt(
            "KA-PT00001",
            Fund.CreateCash(1, new DateOnly(2026, 12, 1), Now),
            amount,
            leaseId: 1,
            "101",
            debts,
            new FundEntryOrigin(Guid.NewGuid().ToString(), 1, Now, Now));

    private static Bill NewBill(
        Lease lease, (decimal Electricity, decimal Water) moveIn, MeterInput electricity, MeterInput water, Property? property = null)
    {
        property ??= NewProperty(WaterPricing.PerCubicMeter, 15_000);
        var previous = MeterReading.CreateMoveIn(lease, property.WaterPricing, moveIn.Electricity, moveIn.Water, Now);
        var current = MeterReading.CreatePeriodic(
            lease,
            December.FirstDay,
            December.LastDay,
            property.WaterPricing,
            electricity,
            property.WaterPricing == WaterPricing.PerCubicMeter ? water : NotRead,
            Now);
        ServiceFee[] fees =
        [
            ServiceFee.Create(1, "Wifi", ServiceFeeBasis.PerRoom, 50_000, Now),
            ServiceFee.Create(1, "Rác", ServiceFeeBasis.PerRoom, 20_000, Now),
            ServiceFee.Create(1, "Giữ xe", ServiceFeeBasis.PerVehicle, 100_000, Now),
        ];
        return Bill.CreateMonthly("KA-HD00001", property, lease, new MonthlyReading(December, "101", previous, current), fees, 1, Now);
    }

    private static Property NewProperty(WaterPricing waterPricing, long waterPrice) =>
        Property.Create("KA", PropertySettings.Create("Khu A", "12 Lê Lợi", 3_500, waterPricing, waterPrice, billingDay: null), Now);

    private static Lease NewLease(DateOnly startDate, int occupantCount = 2, int vehicleCount = 1) =>
        Lease.Create(
            Room.Create(1, RoomDetails.Create("101", null, 2_500_000, 3), isUnderRepair: false, Now),
            mainTenantId: 1,
            LeaseTerms.Create(startDate, null, rent: 2_500_000, 2_500_000, occupantCount, vehicleCount),
            Guid.NewGuid().ToString(),
            Now);

    private static (decimal Electricity, decimal Water) From(decimal electricity, decimal water) => (electricity, water);

    private static MeterInput Input(decimal reading) => new(reading, null, null);

    private static void AssertCode(string code, Action action) => Assert.Equal(code, Assert.Throws<BusinessRuleException>(action).Code);
}
