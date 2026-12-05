using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Sales;

/// <summary>
/// Đơn hàng; đơn đã hoàn tất là hoá đơn (mục 9.3, don_hang). Chuyển trạng thái theo mục 4.1:
/// [mới] → DRAFT hoặc COMPLETED; DRAFT → COMPLETED hoặc CANCELLED; COMPLETED → CANCELLED.
/// Phương thức chỉ chặn lỗi lập trình; quyết định trả lời người dùng nằm ở use case (mục 4 thiết kế source base, chi tiết 3).
/// </summary>
public sealed class Order
{
    public const string OrderCodePrefix = "DH";
    public const string InvoiceCodePrefix = "HD";
    public const int MaxCancelReasonLength = 200;

    private const int FirstVersion = 1;

    private static readonly HashSet<(OrderStatus From, OrderStatus To)> AllowedTransitions =
    [
        (OrderStatus.Draft, OrderStatus.Completed),
        (OrderStatus.Draft, OrderStatus.Cancelled),
        (OrderStatus.Completed, OrderStatus.Cancelled),
    ];

    private readonly List<OrderLine> _lines = [];

    private Order()
    {
    }

    public long Id { get; private set; }

    public string OrderCode { get; private set; } = null!;

    public string? InvoiceCode { get; private set; }

    public OrderStatus Status { get; private set; }

    public string? LicensePlate { get; private set; }

    public string? CustomerName { get; private set; }

    public string? CustomerPhone { get; private set; }

    public string? CustomerUnaccentedName { get; private set; }

    public long TotalListAmount { get; private set; }

    public long TotalLineAmount { get; private set; }

    public DiscountType? OrderDiscountType { get; private set; }

    public decimal? OrderDiscountPercent { get; private set; }

    public long OrderDiscountAmount { get; private set; }

    public long AmountDue { get; private set; }

    public long CashReceived { get; private set; }

    public long ChangeAmount { get; private set; }

    public long CreatedById { get; private set; }

    public long? CollectedById { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public long? CustomerId { get; private set; }

    public long DebtAmount { get; private set; }

    public string? CancelReason { get; private set; }

    public string ClientOrderId { get; private set; } = null!;

    public string? PaymentAttemptId { get; private set; }

    public bool IsOffline { get; private set; }

    public long? DeviceId { get; private set; }

    public DateTimeOffset? LastConnectedAt { get; private set; }

    public string? TemporaryCode { get; private set; }

    public DateTimeOffset? SyncedAt { get; private set; }

    public long? RecreatedFromOrderId { get; private set; }

    public int Version { get; private set; }

    public BusinessLine BusinessLine { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    /// <summary>Giảm giá cả đơn như người dùng đã nhập, dựng lại từ các cột.</summary>
    public OrderDiscount? OrderDiscount => OrderDiscountType switch
    {
        null => null,
        DiscountType.Amount => OrderDiscount.ByAmount(OrderDiscountAmount),
        DiscountType.Percent => OrderDiscount.ByPercent(OrderDiscountPercent ?? 0),
        _ => throw new InvalidOperationException($"Kiểu giảm lạ {OrderDiscountType}."),
    };

    /// <summary>Lưu tạm lần đầu (4.3): mã DH đã cấp sẵn, phiên bản 1.</summary>
    public static Order CreateDraft(string orderCode, string clientOrderId, DraftContent content, long createdById, DateTimeOffset now)
    {
        var order = new Order
        {
            OrderCode = orderCode,
            ClientOrderId = clientOrderId,
            Status = OrderStatus.Draft,
            CreatedById = createdById,
            Version = FirstVersion,
            BusinessLine = BusinessLine.CarWash,
            CreatedAt = now,
        };
        order.ApplyDraftContent(content, now);
        return order;
    }

    /// <summary>Lưu tạm lần sau với nội dung mới (N32): tăng phiên bản để máy khác biết đơn đã đổi.</summary>
    /// <returns>
    /// Các dòng cũ đã bị thay. Người gọi xoá chúng qua repository, vì khoá ngoại không xoá dây chuyền (AppDbContext.RestrictDeletes).
    /// </returns>
    public IReadOnlyList<OrderLine> ReplaceDraft(DraftContent content, DateTimeOffset now)
    {
        EnsureStatus(OrderStatus.Draft);
        var oldLines = _lines.ToList();
        ApplyDraftContent(content, now);
        Version++;
        return oldLines;
    }

    /// <summary>
    /// Gửi lại Lưu tạm có nội dung giống hệt bản đã lưu thì coi là thành công (4.3). So phần người dùng nhập, không so phần
    /// máy chủ tự tính.
    /// </summary>
    public bool HasSameContent(DraftContent content) =>
        LicensePlate == content.Contact.LicensePlate
        && CustomerName == content.Contact.CustomerName
        && CustomerPhone == content.Contact.CustomerPhone
        && Equals(OrderDiscount, content.OrderDiscount)
        && _lines.Count == content.Lines.Count
        && _lines.OrderBy(line => line.SortOrder).Zip(content.Lines).All(pair => IsSameLine(pair.First, pair.Second));

    /// <summary>Huỷ đơn lưu tạm (4.4): lý do không bắt buộc, không đụng quỹ và doanh thu.</summary>
    public void CancelDraft(long cancelledById, string? reason, DateTimeOffset now)
    {
        MoveTo(OrderStatus.Cancelled);
        CancelledById = cancelledById;
        CancelledAt = now;
        CancelReason = OptionalReason(reason);
        UpdatedAt = now;
        Version++;
    }

    /// <summary>Kiểm tra một cặp trạng thái có hợp lệ theo mục 4.1, để test duyệt mọi cặp.</summary>
    public static bool CanMove(OrderStatus from, OrderStatus to) => AllowedTransitions.Contains((from, to));

    private static bool IsSameLine(OrderLine stored, DraftLine line) =>
        stored.ProductId == line.Product.ProductId
        && stored.Quantity == line.Quantity
        && stored.UnitPrice == line.UnitPrice
        && Equals(stored.Discount, line.Discount)
        && stored.Note == line.Note;

    private static string? OptionalReason(string? reason)
    {
        var normalized = NameRules.Normalize(reason);
        if (normalized.Length > MaxCancelReasonLength)
        {
            throw SalesErrors.InvalidCancelReason();
        }

        return normalized.Length == 0 ? null : normalized;
    }

    private void ApplyDraftContent(DraftContent content, DateTimeOffset now)
    {
        // M04: cần ít nhất 1 dòng để lưu hoặc thanh toán
        if (content.Lines.Count == 0)
        {
            throw SalesErrors.OrderEmpty();
        }

        var price = OrderPricing.Calculate(
            [.. content.Lines.Select(line => new LinePriceInput(line.Quantity, line.UnitPrice, line.Discount))],
            content.OrderDiscount);

        LicensePlate = content.Contact.LicensePlate;
        CustomerName = content.Contact.CustomerName;
        CustomerPhone = content.Contact.CustomerPhone;
        CustomerUnaccentedName = content.Contact.CustomerName is { } name ? DiacriticsRemover.ToUnaccentedLowercase(name) : null;
        OrderDiscountType = content.OrderDiscount switch
        {
            null => null,
            AmountOrderDiscount => DiscountType.Amount,
            _ => DiscountType.Percent,
        };
        OrderDiscountPercent = (content.OrderDiscount as PercentOrderDiscount)?.Percent;
        OrderDiscountAmount = price.OrderDiscountAmount;
        TotalListAmount = price.TotalListAmount;
        TotalLineAmount = price.TotalLineAmount;
        AmountDue = price.AmountDue;

        _lines.Clear();
        for (var index = 0; index < content.Lines.Count; index++)
        {
            // Đơn lưu tạm để giá vốn 0 (9.3)
            _lines.Add(OrderLine.Create(index + 1, content.Lines[index], price.Lines[index], unitCostPrice: 0, now));
        }

        UpdatedAt = now;
    }

    private void MoveTo(OrderStatus next)
    {
        if (!CanMove(Status, next))
        {
            throw new InvalidOperationException($"Đơn {OrderCode} không chuyển được từ {Status} sang {next}.");
        }

        Status = next;
    }

    private void EnsureStatus(OrderStatus expected)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException($"Đơn {OrderCode} đang {Status}, cần {expected}.");
        }
    }
}
