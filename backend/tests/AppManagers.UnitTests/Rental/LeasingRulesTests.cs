using AppManagers.Shared.Common;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace AppManagers.UnitTests.Rental;

/// <summary>Quy tắc của khách thuê, hợp đồng, chỉ số lúc vào (PF08–PF10, mục 17.5, 17.8), không cần cơ sở dữ liệu.</summary>
public sealed class LeasingRulesTests
{
    private const string IdempotencyKey = "6f1c2a52-4f43-4c4e-9a37-0b8d1f1e2c11";

    private static readonly DateTimeOffset Now = new(2026, 12, 12, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly StartDate = new(2026, 12, 10);

    [Fact]
    public void PhoneAndIdNumberKeepOnlyDigits()
    {
        var tenant = NewTenant(phone: "0909 123.412", idNumber: " 079-096 001 234 ");

        Assert.Equal("0909123412", tenant.Phone);
        Assert.Equal("079096001234", tenant.IdNumber);
    }

    [Theory]
    [InlineData("12345678", null, "INVALID_PHONE")]
    [InlineData("0909a23412", null, "INVALID_PHONE")]
    [InlineData(null, "0790960012", "INVALID_ID_NUMBER")]
    [InlineData(null, "07909600123x", "INVALID_ID_NUMBER")]
    public void WrongPhoneOrIdNumberIsRejected(string? phone, string? idNumber, string code) =>
        AssertInvalid(code, () => NewTenant(phone, idNumber));

    [Theory]
    [InlineData("2026-12-13")]
    [InlineData("1899-12-31")]
    public void BirthDateOutsideTheRuleIsRejected(string birthDate) =>
        AssertInvalid(
            "INVALID_BIRTH_DATE",
            () => Tenant.Create(1, "Võ Minh Khôi", null, DateOnly.ParseExact(birthDate, "yyyy-MM-dd", null), null, IdempotencyKey, Now));

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, "image/png")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 }, "image/webp")]
    public void PhotoTypeComesFromItsContent(byte[] content, string contentType) =>
        Assert.Equal(contentType, TenantDocument.Create(1, DocumentSide.Front, content, Now).ContentType);

    [Fact]
    public void PhotoMustBeAnImageOfAtMostTwoMegabytes()
    {
        AssertInvalid("INVALID_DOCUMENT_IMAGE", () => TenantDocument.Create(1, DocumentSide.Front, "<html>"u8.ToArray(), Now));
        AssertInvalid("INVALID_DOCUMENT_IMAGE", () => TenantDocument.Create(1, DocumentSide.Front, [], Now));
        AssertInvalid(
            "DOCUMENT_IMAGE_TOO_LARGE",
            () => TenantDocument.Create(1, DocumentSide.Front, new byte[TenantDocument.MaxContentBytes + 1], Now));
    }

    [Fact]
    public void LeaseMayEndOnItsFirstDayButNotBefore()
    {
        Assert.Equal(StartDate, Terms(endDate: StartDate).EndDate);
        Assert.Null(Terms(endDate: null).EndDate);
        AssertInvalid("INVALID_LEASE_DATES", () => Terms(endDate: StartDate.AddDays(-1)));
        AssertInvalid("INVALID_LEASE_DATES", () => LeaseTerms.Create(null, null, 1, 0, 1, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void OccupantCountOutsideTheRuleIsRejected(int occupantCount) =>
        AssertInvalid("INVALID_OCCUPANT_COUNT", () => Terms(occupantCount: occupantCount));

    // PF02: không có hai hợp đồng còn hiệu lực ở một phòng; phòng đang sửa cũng không cho thuê
    [Fact]
    public void OnlyVacantRoomCanBeLeased()
    {
        var room = NewRoom(isUnderRepair: false);
        NewLease(room);

        Assert.Equal(RoomStatus.Occupied, room.Status);
        Assert.Equal(LeasingErrors.RoomNotVacantCode, Assert.Throws<BusinessRuleException>(() => NewLease(room)).Code);
        Assert.Equal(
            LeasingErrors.RoomNotVacantCode, Assert.Throws<BusinessRuleException>(() => NewLease(NewRoom(isUnderRepair: true))).Code);
    }

    [Fact]
    public void NamedOccupantsNeverExceedTheOccupantCount()
    {
        var lease = NewLease(NewRoom(isUnderRepair: false), Terms(occupantCount: 2));

        Assert.NotNull(lease.AddOccupant(tenantId: 2, coOccupantCount: 0, Now));
        AssertInvalid("INVALID_OCCUPANT_COUNT", () => lease.AddOccupant(tenantId: 3, coOccupantCount: 1, Now));
        AssertInvalid("INVALID_OCCUPANT_COUNT", () => lease.Update(Terms(occupantCount: 1), depositHeld: 0, coOccupantCount: 1, Now));
    }

    [Fact]
    public void AgreedDepositNeverFallsBelowTheDepositHeld()
    {
        var lease = NewLease(NewRoom(isUnderRepair: false), Terms(deposit: 2_500_000));

        Assert.Equal(
            LeasingErrors.DepositExceededCode,
            Assert.Throws<BusinessRuleException>(() => lease.EnsureCanReceiveDeposit(1_500_001, depositHeld: 1_000_000)).Code);
        Assert.Equal(
            LeasingErrors.DepositExceededCode,
            Assert.Throws<BusinessRuleException>(() => lease.Update(Terms(deposit: 999_999), depositHeld: 1_000_000, 0, Now)).Code);
        lease.EnsureCanReceiveDeposit(1_500_000, depositHeld: 1_000_000);
    }

    [Fact]
    public void WaterReadingIsRequiredOnlyWhenWaterIsPricedByVolume()
    {
        var lease = NewLease(NewRoom(isUnderRepair: false));

        Assert.Null(MeterReading.CreateMoveIn(lease, WaterPricing.PerPerson, 2_000m, water: null, Now).WaterReading);
        AssertInvalid("INVALID_METER_READING", () => MeterReading.CreateMoveIn(lease, WaterPricing.PerCubicMeter, 2_000m, water: null, Now));
        AssertInvalid("INVALID_METER_READING", () => MeterReading.CreateMoveIn(lease, WaterPricing.PerPerson, electricity: null, 1m, Now));
    }

    // 17.5 quy tắc 8: tối đa một chữ số lẻ
    [Theory]
    [InlineData("50.0", true)]
    [InlineData("9999999.9", true)]
    [InlineData("50.05", false)]
    [InlineData("-0.1", false)]
    [InlineData("10000000", false)]
    public void ReadingHasAtMostOneDecimalDigit(string reading, bool isAccepted)
    {
        var lease = NewLease(NewRoom(isUnderRepair: false));
        var value = decimal.Parse(reading, System.Globalization.CultureInfo.InvariantCulture);

        if (isAccepted)
        {
            Assert.Equal(value, MeterReading.CreateMoveIn(lease, WaterPricing.PerCubicMeter, 0, value, Now).WaterReading);
        }
        else
        {
            AssertInvalid("INVALID_METER_READING", () => MeterReading.CreateMoveIn(lease, WaterPricing.PerCubicMeter, 0, value, Now));
        }
    }

    private static Tenant NewTenant(string? phone = null, string? idNumber = null) =>
        Tenant.Create(propertyId: 1, " Võ Minh Khôi ", phone, birthDate: null, idNumber, IdempotencyKey, Now);

    private static Room NewRoom(bool isUnderRepair) => Room.Create(1, RoomDetails.Create("104", null, 2_500_000, 3), isUnderRepair, Now);

    private static LeaseTerms Terms(DateOnly? endDate = null, long deposit = 0, int occupantCount = 2) =>
        LeaseTerms.Create(StartDate, endDate, rent: 2_500_000, deposit, occupantCount, vehicleCount: 1);

    private static Lease NewLease(Room room, LeaseTerms? terms = null) =>
        Lease.Create(room, mainTenantId: 1, terms ?? Terms(), Guid.NewGuid().ToString(), Now);

    private static void AssertInvalid(string code, Func<object?> action)
    {
        var error = Assert.Throws<BusinessRuleException>(action);
        Assert.Equal(code, error.Code);
        Assert.Equal(BusinessRuleKind.Invalid, error.Kind);
    }

    private static void AssertInvalid(string code, Action action) =>
        AssertInvalid(code, () =>
        {
            action();
            return null;
        });
}
