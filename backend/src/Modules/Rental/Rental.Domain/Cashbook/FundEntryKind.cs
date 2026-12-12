namespace Rental.Domain.Cashbook;

/// <summary>Loại giao dịch quỹ khu (mục 17.9). Tiền phòng, nhận cọc, trả cọc thêm cùng chứng từ sinh ra chúng.</summary>
public enum FundEntryKind
{
    /// <summary>Chi phí của khu: phiếu chi, trừ vào lợi nhuận (17.5 quy tắc 26).</summary>
    Expense,
    OtherIn,
    FundTransfer,
}
