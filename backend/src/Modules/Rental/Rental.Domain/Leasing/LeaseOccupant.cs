namespace Rental.Domain.Leasing;

/// <summary>Người ở cùng khách chính (mục 17.9, nguoi_o_cung).</summary>
public sealed class LeaseOccupant
{
    private LeaseOccupant()
    {
    }

    internal static LeaseOccupant Create(long leaseId, long tenantId, DateTimeOffset now) =>
        new() { LeaseId = leaseId, TenantId = tenantId, CreatedAt = now };

    public long Id { get; private set; }

    public long LeaseId { get; private set; }

    public long TenantId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
