namespace Rental.Domain.Leasing;

/// <summary>Loại lần chốt chỉ số (mục 17.9, chi_so.loai). Chốt hằng tháng, trả phòng thêm cùng việc sinh ra chúng.</summary>
public enum MeterReadingKind
{
    /// <summary>Lúc nhận phòng: số cũ của hoá đơn đầu tiên (17.5 quy tắc 8).</summary>
    MoveIn,
}
