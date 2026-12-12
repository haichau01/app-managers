using AppManagers.Shared.Common;
using Rental.Domain.Common;

namespace Rental.Domain.Properties;

/// <summary>Phần sửa được của khu (PF01, PM04), đã kiểm tra hết trước khi gán để dữ liệu sai không đổi được một nửa.</summary>
public sealed record PropertySettings
{
    public const int MaxNameLength = 50;
    public const int MaxAddressLength = 200;

    // Tháng nào cũng có ngày 28; muốn muộn hơn thì chọn ngày cuối tháng
    public const int MaxBillingDay = 28;

    public const string InvalidAddressCode = "INVALID_ADDRESS";
    public const string InvalidElectricityPriceCode = "INVALID_ELECTRICITY_PRICE";
    public const string InvalidWaterPriceCode = "INVALID_WATER_PRICE";
    public const string InvalidBillingDayCode = "INVALID_BILLING_DAY";

    private PropertySettings()
    {
    }

    public string Name { get; private init; } = null!;

    public string? Address { get; private init; }

    public long ElectricityPrice { get; private init; }

    public WaterPricing WaterPricing { get; private init; }

    public long WaterPrice { get; private init; }

    public int? BillingDay { get; private init; }

    public static PropertySettings Create(
        string name, string? address, long? electricityPrice, WaterPricing waterPricing, long? waterPrice, int? billingDay) => new()
    {
        Name = NameRules.RequireName(name, MaxNameLength, "Tên nhà trọ"),
        Address = OptionalAddress(address),
        ElectricityPrice = PriceRules.RequirePrice(electricityPrice, InvalidElectricityPriceCode, "Giá điện"),
        WaterPricing = waterPricing,
        WaterPrice = PriceRules.RequirePrice(waterPrice, InvalidWaterPriceCode, "Giá nước"),
        BillingDay = billingDay is null or (>= 1 and <= MaxBillingDay)
            ? billingDay
            : throw RentalErrors.Invalid(InvalidBillingDayCode, $"Ngày làm hoá đơn phải từ 1 đến {MaxBillingDay}, hoặc ngày cuối tháng."),
    };

    private static string? OptionalAddress(string? address)
    {
        var normalized = NameRules.Normalize(address);
        if (normalized.Length > MaxAddressLength)
        {
            throw RentalErrors.Invalid(InvalidAddressCode, $"Địa chỉ tối đa {MaxAddressLength} ký tự.");
        }

        return normalized.Length == 0 ? null : normalized;
    }
}
