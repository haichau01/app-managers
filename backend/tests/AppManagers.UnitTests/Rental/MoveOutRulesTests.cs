using System.Globalization;
using AppManagers.Shared.Common;
using Rental.Domain.Billing;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace AppManagers.UnitTests.Rental;

/// <summary>Hoá đơn cuối và quyết toán cọc khi trả phòng, lấy từ ví dụ 3 mục 17.6 (PNT05).</summary>
public sealed class MoveOutRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 3, 0, 0, TimeSpan.Zero);
    private static readonly MeterInput NotRead = new(null, null, null);

    // PNT05
    [Fact]
    public void MovingOutMatchesExampleThree()
    {
        var lease = NewLease(new DateOnly(2026, 11, 1));

        var bill = NewFinalBill(lease, new DateOnly(2026, 12, 15), BillAdjustment.CreateAddition("Hỏng khoá cửa", 200_000));
        var settlement = MoveOutSettlement.Of(depositHeld: 2_500_000, previousDebt: 0, bill.TotalAmount, billPaid: 0);

        Assert.Equal([1_209_677, 175_000, 30_000, 50_000, 20_000, 100_000, 200_000], bill.Lines.Select(line => line.LineAmount));
        Assert.Equal(15m, bill.Lines[0].Quantity);
        Assert.Equal(1_784_677, bill.TotalAmount);
        Assert.Equal(new MoveOutSettlement(Deducted: 1_784_677, DepositRefund: 715_323, RentRefund: 0, RemainingDebt: 0), settlement);
    }

    // 17.5 quy tắc 6: ngày vào và ngày ra đều tính; ở trọn tháng thì đúng giá thuê
    [Theory]
    [InlineData("2026-12-10", "2026-12-10", 1, 80_645)]
    [InlineData("2026-12-10", "2026-12-12", 3, 241_935)]
    [InlineData("2026-11-01", "2026-12-31", 31, 2_500_000)]
    public void RentCountsBothTheFirstAndTheLastDay(string startDate, string moveOutDate, int days, long rent)
    {
        var bill = NewFinalBill(NewLease(DateOnly.ParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture)), DateOnly.ParseExact(moveOutDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));

        Assert.Equal(days, bill.Lines[0].Quantity);
        Assert.Equal(rent, bill.Lines[0].LineAmount);
    }

    // 17.5 quy tắc 17, 18
    [Theory]
    [InlineData(2_500_000, 2_500_000, 2_500_000, 0, 0)]
    [InlineData(2_500_000, 3_000_000, 2_500_000, 0, 500_000)]
    [InlineData(2_500_000, 0, 0, 2_500_000, 0)]
    [InlineData(0, 1_000_000, 0, 0, 1_000_000)]
    public void DepositPaysTheDebtBeforeItIsReturned(long depositHeld, long totalDebt, long deducted, long refund, long remainingDebt) =>
        Assert.Equal(
            new MoveOutSettlement(deducted, refund, RentRefund: 0, remainingDebt),
            MoveOutSettlement.Of(depositHeld, previousDebt: 0, billTotal: totalDebt, billPaid: 0));

    // 17.5 quy tắc 17a, ví dụ 3a: hoá đơn cuối 1.784.677 thay hoá đơn tháng đã thu đủ, thu một phần, chưa thu, và còn nợ tháng trước
    [Theory]
    [InlineData(0, 3_187_500, 0, 2_500_000, 1_402_823, 0)]
    [InlineData(0, 1_000_000, 784_677, 1_715_323, 0, 0)]
    [InlineData(0, 0, 1_784_677, 715_323, 0, 0)]
    [InlineData(3_000_000, 3_187_500, 2_500_000, 0, 1_402_823, 500_000)]
    public void PaymentsAboveTheFinalBillAreReturned(
        long previousDebt, long billPaid, long deducted, long depositRefund, long rentRefund, long remainingDebt) =>
        Assert.Equal(
            new MoveOutSettlement(deducted, depositRefund, rentRefund, remainingDebt),
            MoveOutSettlement.Of(depositHeld: 2_500_000, previousDebt, billTotal: 1_784_677, billPaid));

    [Fact]
    public void DeductionPaysTheOldestBillFirst()
    {
        BillDebt[] debts = [new(2, new DateOnly(2026, 12, 1), 1_784_677), new(1, new DateOnly(2026, 11, 1), 1_000_000)];

        var deduction = DepositDeduction.Create(leaseId: 1, 2_500_000, debts, Now);

        Assert.Equal([(1L, 1_000_000L), (2L, 1_500_000L)], deduction.BillAllocations.Select(allocation => (allocation.BillId, allocation.Amount)));
    }

    [Theory]
    [InlineData("2026-10-31")]
    [InlineData("2027-01-01")]
    public void MoveOutDateIsWithinTheStay(string moveOutDate)
    {
        var lease = NewLease(new DateOnly(2026, 11, 1));

        var error = Assert.Throws<BusinessRuleException>(() => lease.EnsureCanMoveOutOn(DateOnly.ParseExact(moveOutDate, "yyyy-MM-dd", CultureInfo.InvariantCulture), new DateOnly(2026, 12, 31)));

        Assert.Equal(LeasingErrors.InvalidMoveOutDateCode, error.Code);
    }

    private static Bill NewFinalBill(Lease lease, DateOnly moveOutDate, params BillAdjustment[] adjustments)
    {
        var property = Property.Create("KA", PropertySettings.Create("Khu A", "12 Lê Lợi", 3_500, WaterPricing.PerCubicMeter, 15_000, billingDay: null), Now);
        var previous = MeterReading.CreateMoveIn(lease, property.WaterPricing, 1_370m, 91.5m, Now);
        var current = MeterReading.CreateMoveOut(lease, moveOutDate, property.WaterPricing, NotRead with { Reading = 1_420m }, NotRead with { Reading = 93.5m }, Now);
        ServiceFee[] fees =
        [
            ServiceFee.Create(1, "Wifi", ServiceFeeBasis.PerRoom, 50_000, Now),
            ServiceFee.Create(1, "Rác", ServiceFeeBasis.PerRoom, 20_000, Now),
            ServiceFee.Create(1, "Giữ xe", ServiceFeeBasis.PerVehicle, 100_000, Now),
        ];
        return Bill.CreateFinal(
            "KA-HD00001", property, lease, new MonthlyReading(BillingPeriod.Of(moveOutDate), "101", previous, current), fees, adjustments, 1, Now);
    }

    private static Lease NewLease(DateOnly startDate) =>
        Lease.Create(
            Room.Create(1, RoomDetails.Create("101", null, 2_500_000, 3), isUnderRepair: false, Now),
            mainTenantId: 1,
            LeaseTerms.Create(startDate, null, rent: 2_500_000, 2_500_000, 2, 1),
            Guid.NewGuid().ToString(),
            Now);
}
