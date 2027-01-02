using AppManagers.Shared.Common;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;

namespace CarWash.Domain.Sales;

/// <summary>
/// Đơn hàng; đơn đã hoàn tất là hoá đơn (mục 9.3, don_hang). Chuyển trạng thái theo mục 4.1:
/// [mới] → DRAFT hoặc COMPLETED; DRAFT → COMPLETED hoặc CANCELLED; COMPLETED → CANCELLED.
/// Phương thức chỉ chặn lỗi lập trình; quyết định trả lời người dùng nằm ở use case.
/// </summary>
public sealed class Order
{
    public const string OrderCodePrefix = "DH";
    public const string InvoiceCodePrefix = "HD";
    public const int MaxCancelReasonLength = 200;
    public const int MinInvoiceCancelReasonLength = 3;

    /// <summary>Thời gian khôi phục được hoá đơn đã xoá (F54); quá hạn thì dữ liệu vẫn nằm ở máy chủ.</summary>
    public static readonly TimeSpan TrashRetention = TimeSpan.FromDays(30);

    private const int FirstVersion = 1;

    private static readonly HashSet<(OrderStatus From, OrderStatus To)> AllowedTransitions =
    [
        (OrderStatus.Draft, OrderStatus.Completed),
        (OrderStatus.Draft, OrderStatus.Cancelled),
        (OrderStatus.Completed, OrderStatus.Cancelled),
    ];

    private readonly List<OrderLine> _lines = [];
    private readonly List<Payment> _payments = [];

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

    /// <summary>Lúc vào Thùng rác (F54); trống là chưa xoá. Trạng thái giữ nguyên để khôi phục đúng như cũ.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public long? DeletedById { get; private set; }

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

    public IReadOnlyList<Payment> Payments => _payments;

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

    /// <summary>Thu tiền ngay, không qua lưu tạm (4.1). Mã DH, HD đã cấp sẵn.</summary>
    /// <param name="expectedAmountDue">Số phải trả app đang hiện; máy chủ tính lại, khác thì từ chối (6.1).</param>
    /// <param name="debtor">Khách ghi nợ phần còn thiếu (F41), đã qua bước 6 của <see cref="CheckoutPolicy"/>; trống nếu thu đủ.</param>
    public static Order CreateCompleted(
        string orderCode,
        string invoiceCode,
        string clientOrderId,
        string paymentAttemptId,
        DraftContent content,
        long expectedAmountDue,
        IReadOnlyList<PaymentPart> payments,
        Customer? debtor,
        long collectedById,
        DateTimeOffset now)
    {
        var order = new Order
        {
            OrderCode = orderCode,
            ClientOrderId = clientOrderId,
            Status = OrderStatus.Draft,
            CreatedById = collectedById,
            Version = FirstVersion,
            BusinessLine = BusinessLine.CarWash,
            CreatedAt = now,
        };
        order.Complete(invoiceCode, paymentAttemptId, content, expectedAmountDue, payments, debtor, collectedById, now);
        return order;
    }

    /// <summary>Thu tiền đơn lưu tạm (4.3 bước 7) với nội dung app đang giữ.</summary>
    /// <returns>Các dòng cũ đã bị thay, như <see cref="ReplaceDraft"/>.</returns>
    public IReadOnlyList<OrderLine> CompleteDraft(
        string invoiceCode,
        string paymentAttemptId,
        DraftContent content,
        long expectedAmountDue,
        IReadOnlyList<PaymentPart> payments,
        Customer? debtor,
        long collectedById,
        DateTimeOffset now)
    {
        EnsureStatus(OrderStatus.Draft);
        var oldLines = _lines.ToList();
        Complete(invoiceCode, paymentAttemptId, content, expectedAmountDue, payments, debtor, collectedById, now);
        Version++;
        return oldLines;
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

    /// <summary>
    /// Huỷ hoá đơn (4.4, 6.1 quy tắc 12): bắt buộc lý do 3–200 ký tự; giữ đơn để tra cứu. Phiếu chi hoàn tiền do use case tạo
    /// theo từng khoản thanh toán.
    /// </summary>
    public void CancelInvoice(long cancelledById, string reason, DateTimeOffset now)
    {
        var validReason = NameRules.Normalize(reason);
        if (validReason.Length < MinInvoiceCancelReasonLength || validReason.Length > MaxCancelReasonLength)
        {
            throw SalesErrors.InvalidCancelReason();
        }

        EnsureStatus(OrderStatus.Completed);
        MoveTo(OrderStatus.Cancelled);
        CancelledById = cancelledById;
        CancelledAt = now;
        CancelReason = validReason;
        UpdatedAt = now;
        Version++;
    }

    /// <summary>
    /// Đơn lưu tạm mới của Huỷ và tạo lại (4.4): chép khách, biển số, dòng hàng, giá và giảm giá của hoá đơn đã huỷ; không chép
    /// khoản thanh toán. Mã DH và mã chống trùng mới đã cấp sẵn.
    /// </summary>
    public static Order RecreateFrom(
        Order cancelledInvoice,
        string orderCode,
        string clientOrderId,
        IReadOnlyDictionary<long, SoldProduct> products,
        long createdById,
        DateTimeOffset now)
    {
        if (cancelledInvoice.Status != OrderStatus.Cancelled || cancelledInvoice.InvoiceCode is null)
        {
            throw new InvalidOperationException("Chỉ tạo lại từ hoá đơn đã huỷ.");
        }

        var content = new DraftContent(
            OrderContact.Create(cancelledInvoice.LicensePlate, cancelledInvoice.CustomerName, cancelledInvoice.CustomerPhone),
            cancelledInvoice.OrderDiscount,
            [.. cancelledInvoice._lines.OrderBy(line => line.SortOrder).Select(line => DraftLine.CopyOf(line, products[line.ProductId]))]);
        var order = CreateDraft(orderCode, clientOrderId, content, createdById, now);
        order.RecreatedFromOrderId = cancelledInvoice.Id;
        return order;
    }

    /// <summary>Hoá đơn vào Thùng rác (F54): không còn tính ở đâu. Phiếu quỹ và kho do use case làm cùng lúc.</summary>
    public void MoveToTrash(long deletedById, DateTimeOffset now)
    {
        if (InvoiceCode is null)
        {
            throw SalesErrors.OnlyInvoicesCanBeDeleted();
        }

        DeletedById = deletedById;
        DeletedAt = now;
        UpdatedAt = now;
    }

    public void RestoreFromTrash(DateTimeOffset now)
    {
        if (DeletedAt + TrashRetention <= now)
        {
            throw SalesErrors.TrashExpired();
        }

        DeletedById = null;
        DeletedAt = null;
        UpdatedAt = now;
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

    // Hoàn tất: tính lại tiền, chép tên, danh mục, giá vốn lúc hoàn tất (6.1 quy tắc 11), ghi các khoản thanh toán
    private void Complete(
        string invoiceCode,
        string paymentAttemptId,
        DraftContent content,
        long expectedAmountDue,
        IReadOnlyList<PaymentPart> parts,
        Customer? debtor,
        long collectedById,
        DateTimeOffset now)
    {
        ApplyContent(content, line => line.Product.UnitCostPrice, now);
        if (AmountDue != expectedAmountDue)
        {
            throw SalesErrors.AmountMismatch(AmountDue);
        }

        var cashParts = parts.Where(part => part.IsCash).ToList();
        if (cashParts.Count > 1)
        {
            throw SalesErrors.InvalidPayment("Chỉ một khoản tiền mặt mỗi đơn.");
        }

        var settlement = PaymentSettlement.Settle(
            AmountDue,
            cashParts.FirstOrDefault()?.Amount,
            [.. parts.Where(part => !part.IsCash).Select(part => part.Amount)]);

        // Quy tắc 14: trả thiếu thì phần thiếu phải ghi nợ cho một khách (F41); đã đủ thì không ghi nợ
        if (debtor is null && settlement.Shortfall > 0)
        {
            throw SalesErrors.PaymentShort(settlement.Shortfall);
        }

        if (debtor is not null && settlement.Shortfall == 0)
        {
            throw SalesErrors.InvalidPayment("Khách đã trả đủ, hãy tắt Ghi nợ.");
        }

        MoveTo(OrderStatus.Completed);
        InvoiceCode = invoiceCode;
        PaymentAttemptId = paymentAttemptId;
        CollectedById = collectedById;
        CompletedAt = now;
        CashReceived = settlement.CashReceived;
        ChangeAmount = settlement.ChangeAmount;
        CustomerId = debtor?.Id;
        DebtAmount = settlement.Shortfall;
        foreach (var part in parts)
        {
            // Quỹ chỉ ghi số thực giữ (F19): khoản tiền mặt trừ tiền thối
            _payments.Add(Payment.Create(part, part.IsCash ? settlement.CashKept : part.Amount, now));
        }
    }

    // Đơn lưu tạm để giá vốn 0 (9.3)
    private void ApplyDraftContent(DraftContent content, DateTimeOffset now) => ApplyContent(content, _ => 0, now);

    private void ApplyContent(DraftContent content, Func<DraftLine, decimal> unitCostOf, DateTimeOffset now)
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
            var line = content.Lines[index];
            _lines.Add(OrderLine.Create(index + 1, line, price.Lines[index], unitCostOf(line), now));
        }

        UpdatedAt = now;
    }

    /// <summary>
    /// Hoá đơn bán khi mất mạng (mục 4.10, 9.3): máy đã bán, giờ máy chủ của lần kết nối trước lúc bán, mã tạm, lúc máy chủ nhận.
    /// </summary>
    public void MarkOffline(long deviceId, DateTimeOffset lastConnectedAt, string temporaryCode, DateTimeOffset syncedAt)
    {
        IsOffline = true;
        DeviceId = deviceId;
        LastConnectedAt = lastConnectedAt;
        TemporaryCode = temporaryCode;
        SyncedAt = syncedAt;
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
