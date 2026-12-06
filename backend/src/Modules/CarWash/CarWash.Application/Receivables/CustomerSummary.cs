namespace CarWash.Application.Receivables;

/// <summary>
/// Một khách ở M21, cho cả hai vai trò: còn nợ (6.5 quy tắc 2) và ngày của hoá đơn nợ cũ nhất. Không có giá vốn hay số dư quỹ.
/// </summary>
public sealed record CustomerSummary(
    long Id,
    string Name,
    string? Phone,
    string? LicensePlate,
    bool CanOweDebt,
    bool IsActive,
    long RemainingDebt,
    DateTimeOffset? OldestDebtAt);

/// <summary>Bộ lọc ở M21 như API nhận.</summary>
public static class CustomerFilters
{
    public const string All = "ALL";
    public const string Owing = "OWING";

    public static bool IsKnown(string filter) => filter is All or Owing;
}

/// <summary>
/// Khách theo tên, mỗi lần một trang như M08 (Q2 rà giai đoạn 2). <see cref="TotalDebt"/> là tổng nợ mọi khách, chỉ chủ tiệm
/// nhận (M21); thu ngân nhận trống.
/// </summary>
public sealed record CustomerListPage(IReadOnlyList<CustomerSummary> Items, int TotalCount, int Page, int PageSize, long? TotalDebt);

/// <summary>Chi tiết khách ở M21: thông tin, còn nợ, hoá đơn còn nợ (cũ nhất trước), lịch sử thu nợ (mới nhất trước).</summary>
public sealed record CustomerDetail(
    long Id,
    string Name,
    string? Phone,
    string? LicensePlate,
    bool CanOweDebt,
    bool IsActive,
    long RemainingDebt,
    DateTimeOffset? OldestDebtAt,
    IReadOnlyList<OwedInvoice> OwedInvoices,
    IReadOnlyList<DebtReceiptSummary> DebtReceipts);

/// <summary>Một hoá đơn còn nợ: phải trả, ghi nợ lúc bán, còn nợ. Thu ngân không nhận phải trả, ghi nợ của hoá đơn ngày trước.</summary>
public sealed record OwedInvoice(long OrderId, string InvoiceCode, DateTimeOffset CompletedAt, long? AmountDue, long? DebtAmount, long Remaining);

/// <summary>Một phiếu thu nợ trong lịch sử, kể cả phiếu đã huỷ. Trạng thái là <c>DocumentStatuses</c>.</summary>
public sealed record DebtReceiptSummary(
    long Id,
    string Code,
    DateTimeOffset OccurredAt,
    long Amount,
    string PaymentMethodName,
    string Status,
    string? CancelReason,
    string CreatedByName);

/// <summary>Khách khác có cùng số điện thoại, để M21 cảnh báo trùng (không chặn).</summary>
public sealed record PhoneMatch(long Id, string Name);

/// <summary>Một khách còn nợ ở báo cáo công nợ (mục 10.6): số hoá đơn còn nợ, tổng còn nợ, ngày của hoá đơn nợ cũ nhất.</summary>
public sealed record Debtor(string Name, string? Phone, string? LicensePlate, int OwedInvoiceCount, long RemainingDebt, DateTimeOffset OldestDebtAt);
