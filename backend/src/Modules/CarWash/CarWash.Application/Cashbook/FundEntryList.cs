using CarWash.Application.Common;

namespace CarWash.Application.Cashbook;

/// <summary>Tab ở M12 như API nhận.</summary>
public static class FundScopes
{
    public const string Cash = "CASH";
    public const string BankAccounts = "BANK_ACCOUNTS";
    public const string Total = "TOTAL";

    public static bool IsKnown(string scope) => scope is Cash or BankAccounts or Total;
}

/// <summary>
/// Bộ lọc giao dịch M12 (F25). <see cref="From"/>, <see cref="To"/> là ngày theo giờ Việt Nam, gồm trọn ngày cuối.
/// <see cref="FundId"/> lọc một quỹ trong tab; <see cref="Kind"/> lọc loại giao dịch. <see cref="Page"/> bắt đầu từ 1.
/// </summary>
public sealed record FundEntryListFilter(string Scope, DateOnly From, DateOnly To, long? FundId, string? Kind, PageRequest Page);

/// <summary>
/// Một giao dịch ở M12. Phiếu đã huỷ vẫn có, app gạch ngang (F27). <see cref="IsInternalTransfer"/>: chuyển quỹ mà quỹ bên kia
/// cũng trong tab, không tính thu chi, app hiện màu xám (M12). <see cref="Description"/> của phiếu chi có ghi chú kèm tên loại chi ở trước. <see cref="CounterpartFundName"/> chỉ có khi chuyển quỹ.
/// </summary>
public sealed record FundEntryListItem(
    long Id,
    string Code,
    string Kind,
    string Direction,
    long FundId,
    string FundName,
    string? CounterpartFundName,
    long Amount,
    DateTimeOffset OccurredAt,
    string Description,
    long? OrderId,
    string? InvoiceCode,
    string CreatedByName,
    string Status,
    bool IsInternalTransfer);

/// <summary>Giao dịch mới nhất trước, mỗi lần một trang như M08. Bốn số tổng lấy ở số dư, không đổi theo bộ lọc (M12).</summary>
public sealed record FundEntryListPage(IReadOnlyList<FundEntryListItem> Items, int TotalCount, int Page, int PageSize);

/// <summary>
/// Chi tiết phiếu ở M14. <see cref="IsManual"/>: phiếu tạo tay, có nút Huỷ phiếu; phiếu tự tạo từ đơn thì app ghi
/// "Muốn huỷ, hãy huỷ hoá đơn". Chuyển quỹ có quỹ bên kia; phiếu chi tay có tên loại chi, trống là chưa phân loại.
/// </summary>
public sealed record FundEntryDetail(
    long Id,
    string Code,
    string Kind,
    string Direction,
    long FundId,
    string FundName,
    long? CounterpartFundId,
    string? CounterpartFundName,
    long Amount,
    DateTimeOffset OccurredAt,
    string Description,
    long? OrderId,
    string? InvoiceCode,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    string Status,
    string? CancelReason,
    string? CancelledByName,
    DateTimeOffset? CancelledAt,
    bool IsManual,
    string? ExpenseTypeName);
