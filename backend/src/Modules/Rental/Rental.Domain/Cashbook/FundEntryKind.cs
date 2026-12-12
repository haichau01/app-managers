namespace Rental.Domain.Cashbook;

/// <summary>Loại giao dịch quỹ khu (mục 17.9). Tiền phòng, trả cọc thêm cùng chứng từ sinh ra chúng.</summary>
public enum FundEntryKind
{
    /// <summary>Chi phí của khu: phiếu chi, trừ vào lợi nhuận (17.5 quy tắc 26).</summary>
    Expense,
    OtherIn,
    FundTransfer,

    /// <summary>Nhận cọc của một hợp đồng: vào quỹ nhưng không phải doanh thu (17.5 quy tắc 16).</summary>
    DepositIn,
}
