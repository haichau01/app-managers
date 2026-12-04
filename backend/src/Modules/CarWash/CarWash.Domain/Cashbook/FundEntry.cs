using CarWash.Domain.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Giao dịch quỹ: phiếu thu, phiếu chi, chuyển quỹ (mục 9.3, giao_dich_quy). Tạo qua factory theo loại (mục 4 thiết kế source base).</summary>
public sealed class FundEntry
{
    private FundEntry()
    {
    }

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
