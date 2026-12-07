using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;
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
    DraftContentBuilder contentBuilder,
    IAuditLogQueries auditLogs,
    TimeProvider timeProvider)
{
    // Quy tắc 5: giờ bán cũ hơn 7 ngày là vướng
    private static readonly TimeSpan MaxSaleAge = TimeSpan.FromDays(7);

    // Giờ bán là giờ điện thoại đã chỉnh theo độ lệch đo được, sai số vài giây; quá mức này mới coi là giờ tương lai
    internal static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(1);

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

        if (await BlockReasonBeforeCheckoutAsync(command, sender, cancellationToken) is { } reason)
        {
            return await AddPendingAsync(command, sender, serverAmountDue: null, reason, cancellationToken);
        }

        try
        {
            return await CheckoutAsync(command, sender, cancellationToken);
        }
        catch (BusinessRuleException error)
        {
            // Mọi lỗi nghiệp vụ đều vào Chờ xử lý: tiền đã thu thật, không được để đơn kẹt mãi trên điện thoại (quy tắc 5, 6)
            return await AddPendingAsync(command, sender, ServerAmountOf(error), BlockReasonOf(error), cancellationToken);
        }
    }

    /// <summary>
    /// Ghi hoá đơn trong transaction có khoá 1 (mã chống trùng của đơn, mục 5 thiết kế source base). Ghi đơn chờ cũng lấy khoá
    /// này, nên hai lần gửi cùng lúc không thể một lần thành hoá đơn, một lần thành đơn chờ.
    /// </summary>
    private Task<OfflineCheckoutResult> CheckoutAsync(OfflineCheckoutCommand command, OfflineSender sender, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                if (await FindRecordedAsync(command.Checkout, transactionToken) is { } recorded)
                {
                    return recorded;
                }

                var offline = new OfflineSale(sender.DeviceId, command.SoldAt, command.LastConnectedAt, command.TemporaryCode);
                var result = await checkoutHandler.CheckoutWithinTransactionAsync(
                    command.Checkout,
                    new SalesActor(command.SellerId, sender.IsOwner),
                    offline,
                    transactionToken);
                return InvoiceResult(result.OrderId);
            },
            cancellationToken);

    /// <summary>Lấy khoá 1 rồi tìm kết quả của lần gửi khác đã ghi: đơn chờ hoặc hoá đơn cùng mã lần thanh toán.</summary>
    private async Task<OfflineCheckoutResult?> FindRecordedAsync(CheckoutCommand checkout, CancellationToken transactionToken)
    {
        await rowLocks.LockIdempotencyKeyAsync(OrderLocks.OrderIdempotencyScope, checkout.Order.ClientOrderId, transactionToken);
        if (await pendingOrders.FindByPaymentAttemptIdAsync(checkout.PaymentAttemptId, transactionToken) is { } pending)
        {
            return PendingResult(pending);
        }

        return await orders.FindIdByPaymentAttemptIdAsync(checkout.PaymentAttemptId, transactionToken) is { } orderId
            ? InvoiceResult(orderId)
            : null;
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

        if (!Guid.TryParseExact(command.Checkout.Order.ClientOrderId, "D", out _))
        {
            throw SalesErrors.InvalidClientOrderId();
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

    private async Task<string?> BlockReasonBeforeCheckoutAsync(OfflineCheckoutCommand command, OfflineSender sender, CancellationToken cancellationToken)
    {
        if (BlockReasonFromSenderOrSaleTime(command, sender) is { } reason)
        {
            return reason;
        }

        // Mục 4.7 bước 5: đơn bán thử còn sót trên một máy, gửi lên sau lần xoá dữ liệu thử, không được thành hoá đơn thật
        var soldBeforeReset = await auditLogs.ExistsAfterAsync(TestDataReset.ResetTestDataAction, command.SoldAt, cancellationToken);
        return soldBeforeReset ? OfflineBlockReasons.SoldBeforeTestDataReset : null;
    }

    private string? BlockReasonFromSenderOrSaleTime(OfflineCheckoutCommand command, OfflineSender sender)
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
        long? serverAmountDue,
        string blockReason,
        CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var checkout = command.Checkout;

                // Lần gửi khác cùng lúc đã thành đơn chờ hay hoá đơn thì trả kết quả đó, không ghi thêm
                if (await FindRecordedAsync(checkout, transactionToken) is { } recorded)
                {
                    return recorded;
                }

                var pending = PendingOrder.Create(
                    checkout.PaymentAttemptId,
                    checkout.Order.ClientOrderId,
                    command.TemporaryCode,
                    command.SellerId,
                    sender.UserId,
                    sender.DeviceId,
                    amountKept: checkout.ExpectedAmountDue,
                    serverAmountDue ?? await ServerAmountAsync(checkout, transactionToken),
                    command.Payload,
                    blockReason,
                    timeProvider.GetUtcNow());
                pendingOrders.Add(pending);
                await unitOfWork.SaveChangesAsync(transactionToken);
                return PendingResult(pending);
            },
            cancellationToken);

    private static long? ServerAmountOf(BusinessRuleException error) =>
        error.Details.GetValueOrDefault(SalesErrors.AmountDueDetail) as long?;

    /// <summary>
    /// Đơn vướng trước khi tính tiền (gửi hộ, giờ bán, lỗi khác): tính số phải trả để M25 hiện đúng hai số (quy tắc 8). Không tính
    /// được (sản phẩm đã xoá...) thì ghi 0; lúc ghi thành hoá đơn máy chủ vẫn tính lại.
    /// </summary>
    private async Task<long> ServerAmountAsync(CheckoutCommand checkout, CancellationToken transactionToken)
    {
        try
        {
            return (await contentBuilder.PriceAtSalePricesAsync(checkout.Order, transactionToken)).AmountDue;
        }
        catch (BusinessRuleException)
        {
            return 0;
        }
    }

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
    public const string SoldBeforeTestDataReset = "Giờ bán trước lần xoá dữ liệu thử";
    public const string AmountDiffers = "Máy chủ tính ra số tiền khác";
    public const string PaidElsewhere = "Đơn lưu tạm đã được máy khác thu tiền";
    public const string DraftCancelled = "Đơn lưu tạm đã bị huỷ";
    public const string DraftChanged = "Đơn lưu tạm đã bị sửa trên máy khác";
}
