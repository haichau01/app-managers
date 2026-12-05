using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Sales;

/// <summary>Biển số, tên, số điện thoại khách trên đơn (M04), không bắt buộc. Để trống tên thì hiện "Khách lẻ" (F13).</summary>
public sealed record OrderContact
{
    public const int MaxCustomerNameLength = 100;

    private OrderContact(string? licensePlate, string? customerName, string? customerPhone)
    {
        LicensePlate = licensePlate;
        CustomerName = customerName;
        CustomerPhone = customerPhone;
    }

    public static OrderContact Empty { get; } = new(null, null, null);

    public string? LicensePlate { get; }

    public string? CustomerName { get; }

    public string? CustomerPhone { get; }

    public static OrderContact Create(string? licensePlate, string? customerName, string? customerPhone) => new(
        ContactRules.OptionalLicensePlate(licensePlate),
        NameRules.OptionalName(customerName, MaxCustomerNameLength, "Tên khách"),
        ContactRules.OptionalPhone(customerPhone));
}
