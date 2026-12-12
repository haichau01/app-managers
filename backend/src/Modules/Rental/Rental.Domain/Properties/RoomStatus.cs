namespace Rental.Domain.Properties;

/// <summary>Trạng thái phòng (PF02).</summary>
public enum RoomStatus
{
    Vacant,

    /// <summary>Đang thuê: chỉ hợp đồng đặt và bỏ, không chọn tay.</summary>
    Occupied,

    UnderRepair,
}
