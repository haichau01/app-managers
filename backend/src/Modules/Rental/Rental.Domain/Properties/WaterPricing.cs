namespace Rental.Domain.Properties;

/// <summary>Cách tính tiền nước của khu (mục 17.5, quy tắc 11); mỗi khu chọn một cách.</summary>
public enum WaterPricing
{
    /// <summary>Theo khối: tiêu thụ × giá mỗi m³.</summary>
    PerCubicMeter,

    /// <summary>Theo người: số người ở × giá mỗi người.</summary>
    PerPerson,

    /// <summary>Khoán theo phòng.</summary>
    PerRoom,
}
