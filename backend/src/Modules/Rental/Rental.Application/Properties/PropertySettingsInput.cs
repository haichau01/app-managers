using Rental.Application.Common;
using Rental.Domain.Properties;

namespace Rental.Application.Properties;

/// <param name="WaterPricing">PER_CUBIC_METER, PER_PERSON hoặc PER_ROOM.</param>
/// <param name="BillingDay">Null là ngày cuối tháng.</param>
public sealed record PropertySettingsInput(
    string? Name, string? Address, long? ElectricityPrice, string? WaterPricing, long? WaterPrice, int? BillingDay)
{
    internal PropertySettings ToSettings() => PropertySettings.Create(
        Name ?? "",
        Address,
        ElectricityPrice,
        EnumNames.Parse<WaterPricing>(WaterPricing, "cách tính nước"),
        WaterPrice,
        BillingDay);
}

/// <summary>Cài đặt của khu (PM04).</summary>
public sealed record PropertyView(
    long Id,
    string Code,
    string Name,
    string? Address,
    long ElectricityPrice,
    string WaterPricing,
    long WaterPrice,
    int? BillingDay,
    DateTimeOffset? UnderMaintenanceSince)
{
    public static PropertyView Of(Property property) => new(
        property.Id,
        property.Code,
        property.Name,
        property.Address,
        property.ElectricityPrice,
        EnumNames.Of(property.WaterPricing),
        property.WaterPrice,
        property.BillingDay,
        property.UnderMaintenanceSince);
}
