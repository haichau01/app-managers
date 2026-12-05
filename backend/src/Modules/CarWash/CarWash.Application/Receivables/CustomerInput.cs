using CarWash.Domain.Receivables;

namespace CarWash.Application.Receivables;

/// <summary>Các ô của form khách ở M21 như người dùng gõ.</summary>
public sealed record CustomerInput(string Name, string? Phone, string? LicensePlate)
{
    internal CustomerContact ToContact() => CustomerContact.Create(Name, Phone, LicensePlate);
}
