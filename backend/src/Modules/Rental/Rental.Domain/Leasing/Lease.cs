using Rental.Domain.Properties;

namespace Rental.Domain.Leasing;

/// <summary>
/// Hợp đồng thuê một phòng (PF09, mục 17.9, hop_dong). Tiền cọc ở đây là số đã thoả thuận; số đang giữ tính từ phiếu quỹ
/// loại Nhận cọc (17.5 quy tắc 19).
/// </summary>
public sealed class Lease
{
    private Lease()
    {
    }

    /// <summary>Tạo hợp đồng và chuyển phòng sang Đang thuê (mục 17.3).</summary>
    public static Lease Create(Room room, long mainTenantId, LeaseTerms terms, string idempotencyKey, DateTimeOffset now)
    {
        room.Occupy(now);
        var lease = new Lease
        {
            RoomId = room.Id,
            MainTenantId = mainTenantId,
            Status = LeaseStatus.Active,
            IdempotencyKey = idempotencyKey,
            CreatedAt = now,
        };
        lease.Apply(terms, now);
        return lease;
    }

    public long Id { get; private set; }

    public long RoomId { get; private set; }

    public long MainTenantId { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly? EndDate { get; private set; }

    public long Rent { get; private set; }

    public long DepositAmount { get; private set; }

    /// <summary>Tính cả khách chính. Tiền nước và phí theo người tính theo số này (17.5 quy tắc 7, 11).</summary>
    public int OccupantCount { get; private set; }

    public int VehicleCount { get; private set; }

    public LeaseStatus Status { get; private set; }

    public string IdempotencyKey { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <param name="depositHeld">Cọc đang giữ: số thoả thuận không được thấp hơn.</param>
    /// <param name="coOccupantCount">Số người ở cùng đã ghi tên, chưa tính khách chính.</param>
    public void Update(LeaseTerms terms, long depositHeld, int coOccupantCount, DateTimeOffset now)
    {
        if (terms.DepositAmount < depositHeld)
        {
            throw LeasingErrors.DepositExceeded();
        }

        if (terms.OccupantCount <= coOccupantCount)
        {
            throw LeasingErrors.InvalidOccupantCount();
        }

        Apply(terms, now);
    }

    /// <summary>Ghi tên thêm một người. Số người của hợp đồng không tự tăng, vì tăng là đổi tiền hoá đơn.</summary>
    public LeaseOccupant AddOccupant(long tenantId, int coOccupantCount, DateTimeOffset now) =>
        coOccupantCount + 1 < OccupantCount
            ? LeaseOccupant.Create(Id, tenantId, now)
            : throw LeasingErrors.InvalidOccupantCount();

    public void EnsureCanReceiveDeposit(long amount, long depositHeld)
    {
        if (amount > DepositAmount - depositHeld)
        {
            throw LeasingErrors.DepositExceeded();
        }
    }

    private void Apply(LeaseTerms terms, DateTimeOffset now)
    {
        StartDate = terms.StartDate;
        EndDate = terms.EndDate;
        Rent = terms.Rent;
        DepositAmount = terms.DepositAmount;
        OccupantCount = terms.OccupantCount;
        VehicleCount = terms.VehicleCount;
        UpdatedAt = now;
    }
}
