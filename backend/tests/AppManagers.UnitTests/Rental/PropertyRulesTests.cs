using AppManagers.Shared.Common;
using Rental.Domain.Properties;

namespace AppManagers.UnitTests.Rental;

/// <summary>Quy tắc nhập khu, phòng, phí dịch vụ (PF01, PF02, PF13, mục 17.9).</summary>
public sealed class PropertyRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 3, 0, 0, TimeSpan.Zero);

    [Fact]
    public void PropertyCodeIsStoredInUpperCase() =>
        Assert.Equal("KA", Property.Create(" ka ", Settings(), Now).Code);

    [Theory]
    [InlineData("K")]
    [InlineData("KHUAB")]
    [InlineData("K1")]
    [InlineData("ĐA")]
    [InlineData("HD")] // trùng mã hoá đơn, "HD-HD00001" dễ đọc nhầm
    public void PropertyCodeOutsideTheRuleIsRejected(string code) =>
        AssertInvalid("INVALID_PROPERTY_CODE", () => Property.Create(code, Settings(), Now));

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(28)]
    public void BillingDayIsFirstTo28thOrLastDayOfMonth(int? billingDay) =>
        Assert.Equal(billingDay, Settings(billingDay: billingDay).BillingDay);

    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    public void BillingDayOutsideTheRuleIsRejected(int billingDay) =>
        AssertInvalid("INVALID_BILLING_DAY", () => Settings(billingDay: billingDay));

    [Theory]
    [InlineData(null)]
    [InlineData(-1L)]
    [InlineData(1_000_000_000L)]
    public void PricesAreRequiredAndBounded(long? price)
    {
        AssertInvalid("INVALID_ELECTRICITY_PRICE", () => Settings(electricityPrice: price));
        AssertInvalid("INVALID_RENT", () => RoomDetails.Create("101", null, price, maxOccupants: 2));
        AssertInvalid("INVALID_UNIT_PRICE", () => ServiceFee.Create(1, "Wifi", ServiceFeeBasis.PerRoom, price, Now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(100)]
    public void RoomHoldsOneTo99People(int? maxOccupants) =>
        AssertInvalid("INVALID_MAX_OCCUPANTS", () => RoomDetails.Create("101", null, 2_000_000, maxOccupants));

    [Fact]
    public void RoomSwitchesBetweenVacantAndUnderRepair()
    {
        var details = RoomDetails.Create("101", null, 2_000_000, 2);
        var room = Room.Create(1, details, isUnderRepair: true, Now);
        Assert.Equal(RoomStatus.UnderRepair, room.Status);

        room.Update(details, isUnderRepair: false, Now);

        Assert.Equal(RoomStatus.Vacant, room.Status);
    }

    private static PropertySettings Settings(long? electricityPrice = 3_500, int? billingDay = null) =>
        PropertySettings.Create("Khu A", null, electricityPrice, WaterPricing.PerCubicMeter, 20_000, billingDay);

    private static void AssertInvalid(string code, Func<object> create)
    {
        var exception = Assert.Throws<BusinessRuleException>(create);
        Assert.Equal((BusinessRuleKind.Invalid, code), (exception.Kind, exception.Code));
    }
}
