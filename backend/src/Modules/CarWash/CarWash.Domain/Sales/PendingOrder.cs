using AppManagers.Shared.Common;

namespace CarWash.Domain.Sales;

/// <summary>Đơn ngoại tuyến bị vướng khi đồng bộ, chờ chủ tiệm xử lý (mục 4.10, don_cho_xu_ly).</summary>
public sealed class PendingOrder
{
    public const int MaxTemporaryCodeLength = 20;
    public const int MaxBlockReasonLength = 200;
    public const int MinNoteLength = 3;
    public const int MaxNoteLength = 200;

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

    /// <param name="payload">Nguyên văn đơn điện thoại gửi (9.3), để chủ tiệm xem và ghi thành hoá đơn.</param>
    /// <param name="serverAmountDue">Số máy chủ tính lại; 0 khi chưa tính được.</param>
    public static PendingOrder Create(
        string paymentAttemptId,
        string clientOrderId,
        string temporaryCode,
        long sellerId,
        long senderId,
        long deviceId,
        long amountKept,
        long serverAmountDue,
        string payload,
        string blockReason,
        DateTimeOffset now) => new()
        {
            PaymentAttemptId = paymentAttemptId,
            ClientOrderId = clientOrderId,
            TemporaryCode = temporaryCode,
            SellerId = sellerId,
            SenderId = senderId,
            DeviceId = deviceId,
            AmountKept = amountKept,
            ServerAmountDue = serverAmountDue,
            Payload = payload,
            BlockReason = blockReason.Length > MaxBlockReasonLength ? blockReason[..MaxBlockReasonLength] : blockReason,
            Status = PendingOrderStatus.Waiting,
            CreatedAt = now,
            UpdatedAt = now,
        };

    /// <summary>Ghi thành hoá đơn (mục 4.10, quy tắc 6).</summary>
    public void Record(long orderId, long resolvedById, DateTimeOffset now)
    {
        EnsureWaiting();
        Status = PendingOrderStatus.Recorded;
        OrderId = orderId;
        Resolve(resolvedById, now);
    }

    /// <summary>Bỏ khi thực tế không giữ tiền hoặc đã trả lại khách; lý do 3–200 ký tự (M25).</summary>
    public void Discard(string reason, long resolvedById, DateTimeOffset now)
    {
        EnsureWaiting();
        var normalized = NameRules.Normalize(reason);
        if (normalized.Length is < MinNoteLength or > MaxNoteLength)
        {
            throw PendingOrderErrors.InvalidDiscardReason();
        }

        Status = PendingOrderStatus.Discarded;
        Note = normalized;
        Resolve(resolvedById, now);
    }

    private void Resolve(long resolvedById, DateTimeOffset now)
    {
        ResolvedById = resolvedById;
        ResolvedAt = now;
        UpdatedAt = now;
    }

    private void EnsureWaiting()
    {
        if (Status != PendingOrderStatus.Waiting)
        {
            throw PendingOrderErrors.AlreadyResolved();
        }
    }
}
