using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Receivables;

/// <summary>Tên, số điện thoại, biển số của khách ở M21, đã chuẩn hoá. Tên bắt buộc, 1–100 ký tự.</summary>
public sealed record CustomerContact
{
    public const int MaxNameLength = 100;

    private CustomerContact(string name, string? phone, string? licensePlate)
    {
        Name = name;
        Phone = phone;
        LicensePlate = licensePlate;
    }

    public string Name { get; }

    public string? Phone { get; }

    public string? LicensePlate { get; }

    public bool IsIdentifiable => Phone is not null || LicensePlate is not null;

    public static CustomerContact Create(string name, string? phone, string? licensePlate) => new(
        NameRules.RequireName(name, MaxNameLength, "Tên khách"),
        ContactRules.OptionalPhone(phone),
        ContactRules.OptionalLicensePlate(licensePlate));
}
