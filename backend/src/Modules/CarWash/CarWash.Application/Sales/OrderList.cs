using CarWash.Application.Common;

namespace CarWash.Application.Sales;

/// <summary>Tab ở M08 như API nhận.</summary>
public static class OrderListTabs
{
    public const string Invoices = "INVOICES";
    public const string Drafts = "DRAFTS";
    public const string Cancelled = "CANCELLED";

    public static bool IsKnown(string tab) => tab is Invoices or Drafts or Cancelled;
}

/// <summary>
/// Bộ lọc M08. <see cref="From"/>, <see cref="To"/> là ngày theo giờ Việt Nam, gồm trọn ngày cuối; tab Đang chờ không lọc
/// theo ngày. <see cref="IsOwingOnly"/>: lọc "Còn nợ" của tab Hoá đơn.
/// </summary>
public sealed record OrderListFilter(
    string Tab,
    DateOnly From,
    DateOnly To,
    string? Search,
    long? PaymentMethodId,
    PageRequest Page,
    bool IsOwingOnly = false);

/// <summary>
/// Một dòng ở M08. Hình thức theo thứ tự khoản, app ghép "Tiền mặt + Chuyển khoản". <see cref="RemainingDebt"/>: số còn nợ
/// của hoá đơn (6.5 quy tắc 1), app ghi "Còn nợ ..." chữ đỏ.
/// </summary>
public sealed record OrderListItem(
    long Id,
    string OrderCode,
    string? InvoiceCode,
    string Status,
    string? LicensePlate,
    string? CustomerName,
    long AmountDue,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt,
    string? CancelReason,
    IReadOnlyList<string> PaymentMethodNames,
    long RemainingDebt);

/// <summary>
/// Tổng ở đầu M08 (F21, F22). <see cref="Amount"/>: tab Hoá đơn là doanh thu thuần, tab Đang chờ là tổng tạm tính, tab Đã huỷ
/// là 0. <see cref="PaymentMethodAmount"/> chỉ có khi lọc theo hình thức: tổng phần tiền của hình thức đó.
/// <see cref="IsFiltered"/> khi đang tìm hoặc lọc: app ghi "Tổng theo bộ lọc". <see cref="RemainingDebtAmount"/>: tab Hoá đơn,
/// tổng còn nợ của các hoá đơn theo bộ lọc ("Trong đó còn nợ").
/// </summary>
public sealed record OrderListSummary(int Count, long Amount, long? PaymentMethodAmount, bool IsFiltered, long RemainingDebtAmount);

public sealed record OrderListPage(IReadOnlyList<OrderListItem> Items, OrderListSummary Summary, int Page, int PageSize);

/// <summary>Lọc nợ ở tab Hoá đơn M08 như API nhận: mọi hoá đơn, hoặc chỉ hoá đơn còn nợ.</summary>
public static class OrderListFilters
{
    public const string All = "ALL";
    public const string Owing = "OWING";

    public static bool IsKnown(string filter) => filter is All or Owing;
}
