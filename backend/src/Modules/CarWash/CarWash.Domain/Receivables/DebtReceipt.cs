using CarWash.Domain.Common;

namespace CarWash.Domain.Receivables;

/// <summary>Phiếu thu nợ (mục 9.3, phieu_thu_no). Số tiền bằng tổng các phân bổ.</summary>
public sealed class DebtReceipt
{
    private DebtReceipt()
    {
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public long CustomerId { get; private set; }

    public long PaymentMethodId { get; private set; }

    public long FundId { get; private set; }

    public long Amount { get; private set; }

    public long CashReceived { get; private set; }

    public long ChangeAmount { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public long CreatedById { get; private set; }

    public DocumentStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public string IdempotencyKey { get; private set; } = null!;

    public AllocationMode AllocationMode { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
