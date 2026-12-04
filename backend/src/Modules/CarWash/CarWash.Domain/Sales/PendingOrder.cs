namespace CarWash.Domain.Sales;

/// <summary>Đơn ngoại tuyến bị vướng khi đồng bộ, chờ chủ tiệm xử lý (mục 4.10, don_cho_xu_ly).</summary>
public sealed class PendingOrder
{
    private PendingOrder()
    {
    }

    public long Id { get; private set; }

    public string PaymentAttemptId { get; private set; } = null!;

    public string ClientOrderId { get; private set; } = null!;

    public string TemporaryCode { get; private set; } = null!;

    public long SellerId { get; private set; }

    public long SenderId { get; private set; }

    public long DeviceId { get; private set; }

    public long AmountKept { get; private set; }

    public long ServerAmountDue { get; private set; }

    public string Payload { get; private set; } = null!;

    public string BlockReason { get; private set; } = null!;

    public PendingOrderStatus Status { get; private set; }

    public long? OrderId { get; private set; }

    public long? ResolvedById { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public string? Note { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
