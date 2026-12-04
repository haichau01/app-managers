using CarWash.Domain.Common;

namespace CarWash.Domain.Sales;

/// <summary>Đơn hàng; đơn đã hoàn tất là hoá đơn (mục 9.3, don_hang).</summary>
public sealed class Order
{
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
}
