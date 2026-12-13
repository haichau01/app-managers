namespace Rental.Domain.Cashbook;

/// <summary>Loại giao dịch quỹ khu (mục 17.9).</summary>
public enum FundEntryKind
{
    /// <summary>Chi phí của khu: phiếu chi, trừ vào lợi nhuận (17.5 quy tắc 26).</summary>
    Expense,
    OtherIn,
    FundTransfer,

    /// <summary>Nhận cọc của một hợp đồng: vào quỹ nhưng không phải doanh thu (17.5 quy tắc 16).</summary>
    DepositIn,

    /// <summary>Thu tiền hoá đơn của một hợp đồng; khác doanh thu (17.5 quy tắc 24, 25).</summary>
    RentIn,

    /// <summary>Trả lại cọc thừa khi trả phòng; không phải chi phí (17.5 quy tắc 18).</summary>
    DepositOut,

    /// <summary>Trả lại phần tiền phòng đã thu dư khi trả phòng; trừ vào tiền đã thu, không phải chi phí (17.5 quy tắc 17a, 25).</summary>
    RentOut,
}
