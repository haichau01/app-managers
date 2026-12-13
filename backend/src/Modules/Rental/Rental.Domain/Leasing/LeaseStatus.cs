namespace Rental.Domain.Leasing;

/// <summary>Trạng thái hợp đồng (mục 17.9, hop_dong). Ended khi trả phòng, Cancelled khi xoá hợp đồng tạo nhầm.</summary>
public enum LeaseStatus
{
    Active,
    Ended,
    Cancelled,
}
