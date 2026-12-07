using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Nhận đơn bán khi mất mạng (mục 4.10, quy tắc đồng bộ): hợp lệ thì thành hoá đơn như thanh toán thường; bị vướng thì vào
/// Chờ xử lý, chưa vào doanh thu. Gửi lại nhiều lần chỉ ghi một lần: cùng mã lần thanh toán trả về kết quả cũ (4.3 bước 1, 2).
/// </summary>
public sealed class OfflineCheckoutHandler(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IOrderRepository orders,
    IPendingOrderRepository pendingOrders,
    CheckoutHandler checkoutHandler,
    TimeProvider timeProvider)
{
    private const string IdempotencyScope = "car-wash.pending-order";

    // Quy tắc 5: giờ bán cũ hơn 7 ngày là vướng
    private static readonly TimeSpan MaxSaleAge = TimeSpan.FromDays(7);

    // Giờ bán là giờ điện thoại đã chỉnh theo độ lệch đo được, sai số vài giây; quá mức này mới coi là giờ tương lai
    private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(1);

    public async Task<OfflineCheckoutResult> HandleAsync(OfflineCheckoutCommand command, OfflineSender sender, CancellationToken cancellationToken)
    {
        EnsureAcceptable(command, sender);
        var checkout = command.Checkout;

        // Bước 1 mục 4.3: đơn đã vào Chờ xử lý thì trả kết quả hiện tại
        if (await pendingOrders.FindByPaymentAttemptIdAsync(checkout.PaymentAttemptId, cancellationToken) is { } existing)
        {
            return PendingResult(existing);
        }

        // Bước 2: đã thành hoá đơn ở lần gửi trước thì trả hoá đơn đó, kể cả khi nay đã quá 7 ngày
        if (await orders.FindIdByPaymentAttemptIdAsync(checkout.PaymentAttemptId, cancellationToken) is { } recordedOrderId)
        {
            return InvoiceResult(recordedOrderId);
        }

        if (BlockReasonBeforeCheckout(command, sender) is { } reason)
        {
            return await AddPendingAsync(command, sender, checkout.ExpectedAmountDue, reason, cancellationToken);
        }

        try
        {
            var offline = new OfflineSale(sender.DeviceId, command.SoldAt, command.LastConnectedAt, command.TemporaryCode);
            var result = await checkoutHandler.HandleOfflineAsync(checkout, new SalesActor(command.SellerId, sender.IsOwner), offline, cancellationToken);
            return InvoiceResult(result.OrderId);
        }
        catch (BusinessRuleException error)
        {
            // Mọi lỗi nghiệp vụ đều vào Chờ xử lý: tiền đã thu thật, không được để đơn kẹt mãi trên điện thoại (quy tắc 5, 6)
            return await AddPendingAsync(command, sender, ServerAmountOf(error, checkout.ExpectedAmountDue), BlockReasonOf(error), cancellationToken);
        }
    }

    private static void EnsureAcceptable(OfflineCheckoutCommand command, OfflineSender sender)
    {
        // Mục 4.10: khi mất mạng không ghi nợ; đơn ghi nợ làm theo 4.3, không vào hàng chờ đồng bộ
        if (command.Checkout.DebtCustomerId is not null)
        {
            throw PendingOrderErrors.OfflineDebtNotAllowed();
        }

        if (!Guid.TryParseExact(command.Checkout.PaymentAttemptId, "D", out _))
        {
            throw SalesErrors.InvalidPaymentAttemptId();
        }

        // Quy tắc 2: mã tạm dạng T-<mã thiết bị>-0001, thiết bị là máy đang gửi
        if (!command.TemporaryCode.StartsWith($"T-{sender.DeviceCode}-", StringComparison.Ordinal) || command.TemporaryCode.Length > PendingOrder.MaxTemporaryCodeLength)
        {
            throw PendingOrderErrors.InvalidTemporaryCode();
        }

        if (command.SellerId != sender.UserId && !sender.IsOwner)
        {
            throw PendingOrderErrors.NotSeller();
        }
    }

    private string? BlockReasonBeforeCheckout(OfflineCheckoutCommand command, OfflineSender sender)
    {
        if (command.SellerId != sender.UserId)
        {
            return OfflineBlockReasons.SentOnBehalf;
        }

        // Quy tắc 5: so với giờ kết nối lưu kèm đơn và giờ máy chủ lúc nhận, không so với lúc đồng bộ trước đó
        var now = timeProvider.GetUtcNow();
        if (command.SoldAt > now + ClockTolerance)
        {
            return OfflineBlockReasons.SoldInFuture;
        }

        if (command.SoldAt < command.LastConnectedAt)
        {
            return OfflineBlockReasons.SoldBeforeLastConnection;
        }

        return command.SoldAt < now - MaxSaleAge ? OfflineBlockReasons.SoldTooLongAgo : null;
    }

    private Task<OfflineCheckoutResult> AddPendingAsync(
        OfflineCheckoutCommand command,
        OfflineSender sender,
        long serverAmountDue,
        string blockReason,
        CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var checkout = command.Checkout;
                await rowLocks.LockIdempotencyKeyAsync(IdempotencyScope, checkout.PaymentAttemptId, transactionToken);

                // Hai lần gửi cùng lúc cùng bị vướng: lần sau thấy đơn chờ lần trước đã ghi
                if (await pendingOrders.FindByPaymentAttemptIdAsync(checkout.PaymentAttemptId, transactionToken) is { } existing)
                {
                    return PendingResult(existing);
                }

                var pending = PendingOrder.Create(
                    checkout.PaymentAttemptId,
                    checkout.Order.ClientOrderId,
                    command.TemporaryCode,
                    command.SellerId,
                    sender.UserId,
                    sender.DeviceId,
                    amountKept: checkout.ExpectedAmountDue,
                    serverAmountDue,
                    command.Payload,
                    blockReason,
                    timeProvider.GetUtcNow());
                pendingOrders.Add(pending);
                await unitOfWork.SaveChangesAsync(transactionToken);
                return PendingResult(pending);
            },
            cancellationToken);

    // Thu đủ khi mất mạng (không ghi nợ) nên số thực giữ là số phải trả máy điện thoại tính
    private static long ServerAmountOf(BusinessRuleException error, long amountKept) =>
        error.Details.GetValueOrDefault(SalesErrors.AmountDueDetail) is long amountDue ? amountDue : amountKept;

    private static string BlockReasonOf(BusinessRuleException error) => error.Code switch
    {
        SalesErrors.AmountMismatchCode => OfflineBlockReasons.AmountDiffers,
        SalesErrors.AlreadyPaidCode => OfflineBlockReasons.PaidElsewhere,
        SalesErrors.OrderCancelledCode => OfflineBlockReasons.DraftCancelled,
        SalesErrors.OrderVersionConflictCode => OfflineBlockReasons.DraftChanged,
        _ => error.Message,
    };

    private static OfflineCheckoutResult InvoiceResult(long orderId) =>
        new(OfflineCheckoutOutcomes.Invoice, orderId, PendingOrderId: null, PendingStatus: null, BlockReason: null);

    private static OfflineCheckoutResult PendingResult(PendingOrder pending) =>
        new(OfflineCheckoutOutcomes.Pending, pending.OrderId, pending.Id, PendingOrderStatuses.From(pending.Status), pending.BlockReason);
}

/// <summary>Lý do vướng ghi vào đơn chờ (mục 4.10, quy tắc 5), câu ngắn cho chủ tiệm đọc ở M25.</summary>
public static class OfflineBlockReasons
{
    public const string SentOnBehalf = "Chủ tiệm gửi hộ";
    public const string SoldInFuture = "Giờ bán ở tương lai";
    public const string SoldBeforeLastConnection = "Giờ bán sớm hơn giờ kết nối lưu kèm đơn";
    public const string SoldTooLongAgo = "Giờ bán cũ hơn 7 ngày";
    public const string AmountDiffers = "Máy chủ tính ra số tiền khác";
    public const string PaidElsewhere = "Đơn lưu tạm đã được máy khác thu tiền";
    public const string DraftCancelled = "Đơn lưu tạm đã bị huỷ";
    public const string DraftChanged = "Đơn lưu tạm đã bị sửa trên máy khác";
}
