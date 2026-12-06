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
/// theo ngày.
/// </summary>
public sealed record OrderListFilter(
    string Tab,
    DateOnly From,
    DateOnly To,
    string? Search,
    long? PaymentMethodId,
    PageRequest Page);

/// <summary>Một dòng ở M08. Hình thức theo thứ tự khoản, app ghép "Tiền mặt + Chuyển khoản".</summary>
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
    IReadOnlyList<string> PaymentMethodNames);

/// <summary>
/// Tổng ở đầu M08 (F21, F22). <see cref="Amount"/>: tab Hoá đơn là doanh thu thuần, tab Đang chờ là tổng tạm tính, tab Đã huỷ
/// là 0. <see cref="PaymentMethodAmount"/> chỉ có khi lọc theo hình thức: tổng phần tiền của hình thức đó.
/// <see cref="IsFiltered"/> khi đang tìm hoặc lọc: app ghi "Tổng theo bộ lọc".
/// </summary>
public sealed record OrderListSummary(int Count, long Amount, long? PaymentMethodAmount, bool IsFiltered);

public sealed record OrderListPage(IReadOnlyList<OrderListItem> Items, OrderListSummary Summary, int Page, int PageSize);
