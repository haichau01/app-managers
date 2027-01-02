using Rental.Domain.Common;
using Rental.Domain.Leasing;

namespace Rental.Domain.Properties;

/// <summary>Phòng trong khu (mục 17.9, phong). Giá thuê ở đây là giá niêm yết; hợp đồng có thể ghi giá khác.</summary>
public sealed class Room
{
    private Room()
    {
    }

    public static Room Create(long propertyId, RoomDetails details, bool isUnderRepair, DateTimeOffset now)
    {
        var room = new Room { PropertyId = propertyId, Status = RoomStatus.Vacant, CreatedAt = now };
        room.Update(details, isUnderRepair, now);
        return room;
    }

    public long Id { get; private set; }

    public long PropertyId { get; private set; }

    public string Code { get; private set; } = null!;

    public string? FloorOrWing { get; private set; }

    /// <summary>Đồng mỗi tháng.</summary>
    public long Rent { get; private set; }

    public int MaxOccupants { get; private set; }

    public RoomStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Lúc xoá mềm; null là chưa xoá (PF24). Hợp đồng, hoá đơn cũ vẫn trỏ tới phòng.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <param name="isUnderRepair">Phòng đang thuê thì không chuyển sang Đang sửa được: trạng thái theo hợp đồng.</param>
    public void Update(RoomDetails details, bool isUnderRepair, DateTimeOffset now)
    {
        if (Status == RoomStatus.Occupied && isUnderRepair)
        {
            throw RentalErrors.RoomOccupied();
        }

        Code = details.Code;
        FloorOrWing = details.FloorOrWing;
        Rent = details.Rent;
        MaxOccupants = details.MaxOccupants;
        if (Status != RoomStatus.Occupied)
        {
            Status = isUnderRepair ? RoomStatus.UnderRepair : RoomStatus.Vacant;
        }

        UpdatedAt = now;
    }

    /// <summary>Use case kiểm tra trước là phòng không còn người thuê, nợ, cọc.</summary>
    public void SoftDelete(DateTimeOffset now)
    {
        DeletedAt = now;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        DeletedAt = null;
        UpdatedAt = now;
    }

    /// <summary>Có hợp đồng mới. Một phòng chỉ có một hợp đồng còn hiệu lực (PF02).</summary>
    internal void Occupy(DateTimeOffset now)
    {
        if (Status != RoomStatus.Vacant)
        {
            throw LeasingErrors.RoomNotVacant();
        }

        Status = RoomStatus.Occupied;
        UpdatedAt = now;
    }

    internal void Vacate(DateTimeOffset now)
    {
        Status = RoomStatus.Vacant;
        UpdatedAt = now;
    }

    /// <summary>Huỷ trả phòng: khách vẫn ở, kể cả khi phòng vừa đổi sang Đang sửa.</summary>
    internal void Reoccupy(DateTimeOffset now)
    {
        Status = RoomStatus.Occupied;
        UpdatedAt = now;
    }
}
