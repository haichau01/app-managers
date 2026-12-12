namespace Rental.Domain.Leasing;

/// <summary>Trạng thái hợp đồng (mục 17.9, hop_dong). Kết thúc khi trả phòng.</summary>
public enum LeaseStatus
{
    Active,
    Ended,
}
