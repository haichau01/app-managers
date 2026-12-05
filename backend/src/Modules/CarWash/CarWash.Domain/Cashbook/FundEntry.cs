using CarWash.Domain.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Giao dịch quỹ: phiếu thu, phiếu chi, chuyển quỹ (mục 9.3, giao_dich_quy). Tạo qua factory theo loại (mục 4 thiết kế source base).</summary>
public sealed class FundEntry
{
    private FundEntry()
    {
    }

    public const string ReceiptCodePrefix = "PT";

    /// <summary>
    /// Phiếu thu tự tạo cho một khoản thanh toán của hoá đơn (F26). Mã PT đã cấp sẵn trong cùng lần cấp với mã HD
    /// (mục 5 thiết kế source base, bậc 8). Giờ thu là giờ hoàn tất.
    /// </summary>
    public static FundEntry ForSale(
        string code,
        long fundId,
        long orderId,
        long paymentId,
        long amount,
        string invoiceCode,
        long createdById,
        DateTimeOffset occurredAt) => new()
    {
        Code = code,
        FundId = fundId,
        Direction = FundDirection.In,
        Kind = FundEntryKind.Sale,
        Amount = amount,
        OccurredAt = occurredAt,
        Description = $"Thu bán hàng {invoiceCode}",
        OrderId = orderId,
        PaymentId = paymentId,
        Status = DocumentStatus.Active,
        CreatedById = createdById,
        CreatedAt = occurredAt,
        UpdatedAt = occurredAt,
    };

    public const string PaymentVoucherCodePrefix = "PC";

    /// <summary>
    /// Phiếu chi hoàn tiền khi huỷ hoá đơn (6.1 quy tắc 12): ngày huỷ, đúng quỹ đã nhận, một phiếu cho mỗi khoản thanh toán.
    /// Phiếu thu cũ giữ nguyên.
    /// </summary>
    public static FundEntry ForRefund(
        string code,
        long fundId,
        long orderId,
        long paymentId,
        long amount,
        string invoiceCode,
        long createdById,
        DateTimeOffset occurredAt) => new()
    {
        Code = code,
        FundId = fundId,
        Direction = FundDirection.Out,
        Kind = FundEntryKind.Refund,
        Amount = amount,
        OccurredAt = occurredAt,
        Description = $"Hoàn tiền huỷ {invoiceCode}",
        OrderId = orderId,
        PaymentId = paymentId,
        Status = DocumentStatus.Active,
        CreatedById = createdById,
        CreatedAt = occurredAt,
        UpdatedAt = occurredAt,
    };

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public long FundId { get; private set; }

    public FundDirection Direction { get; private set; }

    public FundEntryKind Kind { get; private set; }

    public long Amount { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string Description { get; private set; } = null!;

    public long? OrderId { get; private set; }

    public long? PaymentId { get; private set; }

    public long? DebtReceiptId { get; private set; }

    public long? DebtAllocationId { get; private set; }

    public long? StockDocumentId { get; private set; }

    public string? IdempotencyKey { get; private set; }

    public DocumentStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public long CreatedById { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
