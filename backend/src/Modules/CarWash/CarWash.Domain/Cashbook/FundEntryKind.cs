namespace CarWash.Domain.Cashbook;

/// <summary>Loại giao dịch quỹ (mục 9.3). Mỗi loại đòi khoá ngoại riêng, xem ràng buộc CHECK của fund_entries.</summary>
public enum FundEntryKind
{
    Sale,
    DebtCollection,
    Refund,
    StockPurchase,
    OtherIn,
    OtherOut,
    FundTransfer,
}
