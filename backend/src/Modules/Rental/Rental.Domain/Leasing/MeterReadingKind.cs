namespace Rental.Domain.Leasing;

/// <summary>Loại lần chốt chỉ số (mục 17.9, chi_so.loai).</summary>
public enum MeterReadingKind
{
    /// <summary>Lúc nhận phòng: số cũ của hoá đơn đầu tiên (17.5 quy tắc 8).</summary>
    MoveIn,

    /// <summary>Chốt của một kỳ, để làm hoá đơn tháng.</summary>
    Periodic,

    /// <summary>Lúc trả phòng: số mới của hoá đơn cuối.</summary>
    MoveOut,
}
