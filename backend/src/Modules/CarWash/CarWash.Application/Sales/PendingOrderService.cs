using AppManagers.Shared.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Application.Catalog;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Ghi đơn vướng thành hoá đơn. <see cref="Original"/> và giờ lấy từ nguyên văn đơn điện thoại gửi; chủ tiệm chọn lại hình thức,
/// tài khoản (<see cref="Payments"/>) hoặc giờ bán (<see cref="SoldAt"/>) nếu đó là chỗ vướng (mục 4.10, quy tắc 6).
/// </summary>
public sealed record RecordPendingOrderCommand(
    long PendingOrderId,
    CheckoutCommand Original,
    DateTimeOffset SoldAt,
    DateTimeOffset LastConnectedAt,
    IReadOnlyList<PaymentInput>? Payments);

/// <summary>Đơn chờ xử lý (M25, mục 4.10 quy tắc 6, 8, 9): chỉ chủ tiệm, Api kiểm tra vai trò.</summary>
public sealed class PendingOrderService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IPendingOrderRepository pendingOrders,
    IOrderRepository orders,
    DraftContentBuilder contentBuilder,
    PaymentParts paymentParts,
    CheckoutHandler checkoutHandler,
    IFundEntryRepository fundEntries,
    ICodeGenerator codeGenerator,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    // Hai chủ tiệm cùng xử lý một đơn: người sau chờ rồi thấy đơn đã xử lý, không ghi hai hoá đơn
    private const string ResolveLockScope = "car-wash.pending-order-resolve";

    /// <returns>Id hoá đơn được tạo.</returns>
    public Task<long> RecordAsync(RecordPendingOrderCommand command, long ownerId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var pending = await LockWaitingAsync(command.PendingOrderId, transactionToken);

                // Giờ bán ở tương lai làm hoá đơn và phiếu thu rơi vào ngày chưa tới, báo cáo hôm nay thiếu tiền (quy tắc 6)
                if (command.SoldAt > timeProvider.GetUtcNow() + OfflineCheckoutHandler.ClockTolerance)
                {
                    throw PendingOrderErrors.SoldInFuture();
                }

                var payments = command.Payments ?? command.Original.Payments;
                var parts = await paymentParts.ResolveAsync(payments, command.SoldAt, transactionToken);
                var kept = KeptAmounts(parts, pending.AmountKept);

                // Quy tắc 9: tạo đơn riêng, giữ mã lần thanh toán; mã đã thuộc đơn khác thì sinh mã mới
                var input = await SeparateOrderInputAsync(command.Original.Order, pending, transactionToken);
                var paymentAttemptId = await orders.FindIdByPaymentAttemptIdAsync(pending.PaymentAttemptId, transactionToken) is null
                    ? pending.PaymentAttemptId
                    : Guid.NewGuid().ToString();

                var price = await contentBuilder.PriceAtSalePricesAsync(input, transactionToken);
                var settled = Settle(input, parts, kept, pending.AmountKept, price);

                var checkout = new CheckoutCommand(settled.Input, paymentAttemptId, settled.AmountDue, settled.Payments, DebtCustomerId: null);
                var offline = new OfflineSale(pending.DeviceId, command.SoldAt, command.LastConnectedAt, pending.TemporaryCode);
                var result = await checkoutHandler.CheckoutWithinTransactionAsync(checkout, new SalesActor(pending.SellerId, IsOwner: false), offline, transactionToken);
                var order = await orders.FindForChangeAsync(result.OrderId, transactionToken) ?? throw SalesErrors.OrderNotFound();

                await AddExcessEntriesAsync(order, parts, settled.ExcessTaken, ownerId, transactionToken);
                var now = timeProvider.GetUtcNow();
                pending.Record(order.Id, ownerId, now);
                auditLogger.Log(
                    SalesAudit.RecordPendingOrderAction,
                    SalesAudit.PendingOrdersTable,
                    pending.Id,
                    null,
                    new { order.InvoiceCode, pending.AmountKept, ServerAmountDue = price.AmountDue, order.AmountDue });
                return order.Id;
            },
            cancellationToken);

    /// <summary>Bỏ đơn vướng khi thực tế không giữ tiền hoặc đã trả lại khách, bắt buộc có lý do (quy tắc 6).</summary>
    public Task DiscardAsync(long pendingOrderId, string reason, long ownerId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var pending = await LockWaitingAsync(pendingOrderId, transactionToken);
                pending.Discard(reason, ownerId, timeProvider.GetUtcNow());
                auditLogger.Log(SalesAudit.DiscardPendingOrderAction, SalesAudit.PendingOrdersTable, pending.Id, null, new { pending.TemporaryCode, pending.AmountKept, pending.Note });
            },
            cancellationToken);

    private async Task<PendingOrder> LockWaitingAsync(long pendingOrderId, CancellationToken transactionToken)
    {
        await rowLocks.LockNamedAsync(ResolveLockScope, pendingOrderId.ToString(System.Globalization.CultureInfo.InvariantCulture), transactionToken);
        var pending = await pendingOrders.FindForChangeAsync(pendingOrderId, transactionToken) ?? throw PendingOrderErrors.NotFound();
        if (pending.Status != PendingOrderStatus.Waiting)
        {
            throw PendingOrderErrors.AlreadyResolved();
        }

        return pending;
    }

    private async Task<OrderInput> SeparateOrderInputAsync(OrderInput original, PendingOrder pending, CancellationToken transactionToken)
    {
        var clientOrderId = await orders.FindIdByClientOrderIdAsync(pending.ClientOrderId, transactionToken) is null
            ? pending.ClientOrderId
            : Guid.NewGuid().ToString();

        // Đơn riêng: không trỏ tới đơn lưu tạm gốc hay dòng đã lưu của nó
        return original with
        {
            ClientOrderId = clientOrderId,
            ExpectedVersion = null,
            Lines = [.. original.Lines.Select(line => line with { LineId = null })],
        };
    }

    // Số thực giữ từng khoản: tiền mặt trừ tiền thối, tính như lúc thu trên máy (4.3, quy tắc 14)
    private static List<KeptAmount> KeptAmounts(IReadOnlyList<PaymentPart> parts, long amountKept)
    {
        var settlement = PaymentSettlement.Settle(
            amountKept,
            parts.FirstOrDefault(part => part.IsCash)?.Amount,
            [.. parts.Where(part => !part.IsCash).Select(part => part.Amount)]);
        return [.. parts.Select(part => new KeptAmount(part.IsCash, part.IsCash ? settlement.CashKept : part.Amount))];
    }

    private static SettledPending Settle(OrderInput input, IReadOnlyList<PaymentPart> parts, List<KeptAmount> kept, long amountKept, OrderPrice price)
    {
        var noExcess = new long[parts.Count];
        if (amountKept < price.AmountDue)
        {
            // Thu thiếu: cộng phần thiếu vào giảm cả đơn theo VNĐ (T39), hoá đơn bằng số thực giữ
            var discount = (AmountOrderDiscount)PendingOrderSettlement.DiscountWithShortfall(price.OrderDiscountAmount, price.AmountDue - amountKept);
            var discounted = input with { OrderDiscountType = DiscountTypes.Amount, OrderDiscountAmount = discount.Amount, OrderDiscountPercent = null };
            return new SettledPending(discounted, amountKept, KeptPayments(parts, kept, noExcess), noExcess);
        }

        // Thu dư: hoá đơn ghi số máy chủ tính, phần dư thành phiếu thu khác
        var taken = amountKept > price.AmountDue ? PendingOrderSettlement.TakeExcess(kept, amountKept - price.AmountDue) : noExcess;
        return new SettledPending(input, price.AmountDue, KeptPayments(parts, kept, taken), taken);
    }

    // Tiền mặt gửi đúng số giữ nên không còn tiền thối; khoản đã lấy hết vào phần dư thì bỏ khỏi hoá đơn
    private static List<PaymentInput> KeptPayments(IReadOnlyList<PaymentPart> parts, List<KeptAmount> kept, IReadOnlyList<long> taken) =>
        [.. parts
            .Select((part, index) => new PaymentInput(part.PaymentMethodId, part.FundId, kept[index].Amount - taken[index]))
            .Where(payment => payment.Amount > 0)];

    private async Task AddExcessEntriesAsync(Order order, IReadOnlyList<PaymentPart> parts, IReadOnlyList<long> taken, long ownerId, CancellationToken transactionToken)
    {
        var excessParts = parts.Select((part, index) => (part.FundId, Amount: taken[index])).Where(excess => excess.Amount > 0).ToList();
        if (excessParts.Count == 0)
        {
            return;
        }

        var codes = await codeGenerator.IssueAsync([.. excessParts.Select(_ => FundEntry.ReceiptCodePrefix)], transactionToken);
        for (var index = 0; index < excessParts.Count; index++)
        {
            fundEntries.Add(FundEntry.ForOfflineExcess(
                codes[index],
                excessParts[index].FundId,
                order.Id,
                excessParts[index].Amount,
                order.InvoiceCode!,
                ownerId,
                order.CompletedAt!.Value));
        }
    }

    private sealed record SettledPending(OrderInput Input, long AmountDue, List<PaymentInput> Payments, IReadOnlyList<long> ExcessTaken);
}
