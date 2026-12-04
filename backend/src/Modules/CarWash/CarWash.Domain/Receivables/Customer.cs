using CarWash.Domain.Common;

namespace CarWash.Domain.Receivables;

/// <summary>Khách hàng (mục 9.3, khach_hang).</summary>
public sealed class Customer
{
    private Customer()
    {
    }

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string UnaccentedName { get; private set; } = null!;

    public string? Phone { get; private set; }

    public string? LicensePlate { get; private set; }

    public bool CanOweDebt { get; private set; }

    public bool IsActive { get; private set; }

    public BusinessLine BusinessLine { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
