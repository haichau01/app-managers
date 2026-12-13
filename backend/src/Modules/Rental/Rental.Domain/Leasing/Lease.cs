using Rental.Domain.Properties;

namespace Rental.Domain.Leasing;

/// <summary>
/// Hợp đồng thuê một phòng (PF09, mục 17.9, hop_dong). Tiền cọc ở đây là số đã thoả thuận; số đang giữ tính từ phiếu quỹ
/// loại Nhận cọc (17.5 quy tắc 19).
/// </summary>
public sealed class Lease
{
    public const int MaxCancelReasonLength = 200;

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

    /// <summary>Ngày hết hạn ghi ở hợp đồng; khách có thể trả phòng sớm hoặc muộn hơn.</summary>
    public DateOnly? EndDate { get; private set; }

    /// <summary>Ngày trả phòng; null khi hợp đồng còn hiệu lực.</summary>
    public DateOnly? MoveOutDate { get; private set; }

    /// <summary>Mã chống trùng của lần trả phòng gần nhất; giữ cả khi đã huỷ, để lần gửi lại muộn không trả phòng thêm lần nữa.</summary>
    public string? MoveOutKey { get; private set; }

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

    /// <summary>Trả phòng: hợp đồng kết thúc, phòng về Trống (mục 17.3).</summary>
    public void End(Room room, DateOnly moveOutDate, string moveOutKey, DateTimeOffset now)
    {
        Status = LeaseStatus.Ended;
        MoveOutDate = moveOutDate;
        MoveOutKey = moveOutKey;
        UpdatedAt = now;
        room.Vacate(now);
    }

    /// <summary>Huỷ trả phòng: hợp đồng về Đang hiệu lực, phòng về Đang thuê (17.5 quy tắc 22).</summary>
    public void Reopen(Room room, DateTimeOffset now)
    {
        Status = LeaseStatus.Active;
        MoveOutDate = null;
        UpdatedAt = now;
        room.Reoccupy(now);
    }

    /// <summary>Xoá hợp đồng tạo nhầm: giữ lại để tra cứu, phòng về Trống để tạo lại (17.5 quy tắc 23a).</summary>
    public void Cancel(Room room, DateTimeOffset now)
    {
        Status = LeaseStatus.Cancelled;
        UpdatedAt = now;
        room.Vacate(now);
    }

    /// <param name="today">Ngày trả không ở tương lai: chỉ số cuối phải là số đã đọc.</param>
    public void EnsureCanMoveOutOn(DateOnly moveOutDate, DateOnly today)
    {
        if (moveOutDate < StartDate || moveOutDate > today)
        {
            throw LeasingErrors.InvalidMoveOutDate();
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
