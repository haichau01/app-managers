using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Application.Receivables;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Thanh toán theo mục 4.3: khoá mã chống trùng của đơn, khoá đơn, kiểm tra bước 2–6 (<see cref="CheckoutPolicy"/>), rồi
/// tính lại tiền, ghi hoá đơn, phiếu thu và số nợ trong một transaction (F20, F26, F41). Bấm nhiều lần chỉ ghi một hoá đơn.
/// </summary>
public sealed class CheckoutHandler(
    IUnitOfWork unitOfWork,
    OrderLocks orderLocks,
    ICarWashRowLocks carWashLocks,
    ICustomerRepository customers,
    DraftContentBuilder contentBuilder,
    PaymentParts paymentParts,
    IOrderRepository orders,
    IFundEntryRepository fundEntries,
    OrderStock orderStock,
    ICodeGenerator codeGenerator,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public Task<CheckoutResult> HandleAsync(CheckoutCommand command, SalesActor actor, CancellationToken cancellationToken) =>
        RunAsync(command, actor, offline: null, cancellationToken);

    /// <summary>
    /// Đơn bán khi mất mạng, gửi lúc có kết nối (mục 4.10): giá theo máy lúc bán, doanh thu và phiếu thu theo giờ bán, kho và
    /// giá vốn theo lúc đồng bộ. Lỗi nghiệp vụ ném ra như thanh toán thường; người gọi chuyển đơn sang chờ xử lý.
    /// </summary>
    public Task<CheckoutResult> HandleOfflineAsync(CheckoutCommand command, SalesActor actor, OfflineSale offline, CancellationToken cancellationToken) =>
        RunAsync(command, actor, offline, cancellationToken);

    private Task<CheckoutResult> RunAsync(CheckoutCommand command, SalesActor actor, OfflineSale? offline, CancellationToken cancellationToken)
    {
        // Mã lần thanh toán do app sinh khi mở M06 (4.3); dạng UUID để hai máy không trùng nhau
        if (!Guid.TryParseExact(command.PaymentAttemptId, "D", out _))
        {
            throw SalesErrors.InvalidPaymentAttemptId();
        }

        return unitOfWork.RunInTransactionAsync(transactionToken => CheckoutWithinTransactionAsync(command, actor, offline, transactionToken), cancellationToken);
    }

    /// <summary>
    /// Thân của thanh toán, chạy trong transaction người gọi đã mở; dùng khi ghi đơn vướng thành hoá đơn cùng các phiếu khác
    /// trong một transaction (mục 4.10, quy tắc 6, 8).
    /// </summary>
    internal async Task<CheckoutResult> CheckoutWithinTransactionAsync(
        CheckoutCommand command,
        SalesActor actor,
        OfflineSale? offline,
        CancellationToken transactionToken)
    {
        var order = await orderLocks.LockByClientOrderIdAsync(command.Order.ClientOrderId, transactionToken);

        // Mục 4.3 bước 2–5
        switch (CheckoutPolicy.Decide(order, command.PaymentAttemptId, command.Order.ExpectedVersion))
        {
            case ReplayCheckout replay:
                return new CheckoutResult(replay.OrderId, IsReplay: true);
            case RejectCheckout reject:
                throw reject.Error;
        }

        // Mục 4.3 bước 6; khoá khách (bậc 5) trước khi khoá sản phẩm (bậc 6)
        var debtor = command.DebtCustomerId is { } customerId ? await LockDebtorAsync(customerId, actor, transactionToken) : null;

        // Mục 4.3 bước 7: tính lại tiền, ghi hoá đơn, phiếu thu, số nợ trong một thao tác
        var (content, priceDifferences) = offline is null
            ? (await contentBuilder.BuildAsync(command.Order, order, transactionToken), [])
            : await contentBuilder.BuildAtSalePricesAsync(command.Order, order, transactionToken);
        var parts = await paymentParts.ResolveAsync(command.Payments, transactionToken);
        var completed = await CompleteAsync(command, order, content, parts, debtor, actor, offline, transactionToken);
        if (priceDifferences.Count > 0)
        {
            auditLogger.Log(SalesAudit.OfflinePriceDiffersAction, SalesAudit.OrdersTable, completed.Id, null, new { completed.InvoiceCode, priceDifferences });
        }
        if (debtor is not null)
        {
            // Mục 11.5: ghi nợ được ghi nhật ký
            auditLogger.Log(
                SalesAudit.RecordDebtAction,
                SalesAudit.OrdersTable,
                completed.Id,
                null,
                new { completed.InvoiceCode, completed.CustomerId, completed.DebtAmount });
        }

        return new CheckoutResult(completed.Id, IsReplay: false);
    }

    private async Task<Customer> LockDebtorAsync(long customerId, SalesActor actor, CancellationToken transactionToken)
    {
        await carWashLocks.LockCustomerAsync(customerId, transactionToken);
        var debtor = await customers.FindForChangeAsync(customerId, transactionToken);
        if (debtor is null || debtor.BusinessLine != BusinessLine.CarWash)
        {
            throw CustomerErrors.NotFound();
        }

        CheckoutPolicy.EnsureMayOweDebt(debtor, actor.IsOwner);
        return debtor;
    }

    private async Task<Order> CompleteAsync(
        CheckoutCommand command,
        Order? draft,
        DraftContent content,
        IReadOnlyList<PaymentPart> parts,
        Customer? debtor,
        SalesActor actor,
        OfflineSale? offline,
        CancellationToken transactionToken)
    {
        // Bậc 8: mọi mã của transaction cấp trong một lần gọi; mỗi khoản thanh toán một phiếu thu
        var receiptPrefixes = Enumerable.Repeat(FundEntry.ReceiptCodePrefix, parts.Count);
        var orderPrefixes = draft is null ? new[] { Order.OrderCodePrefix, Order.InvoiceCodePrefix } : [Order.InvoiceCodePrefix];
        var codes = await codeGenerator.IssueAsync([.. orderPrefixes, .. receiptPrefixes], transactionToken);
        var receiptCodes = codes.Skip(orderPrefixes.Length).ToList();
        var now = timeProvider.GetUtcNow();

        // Mục 4.10, quy tắc 3: đơn ngoại tuyến ghi doanh thu và phiếu thu theo giờ bán
        var completedAt = offline?.SoldAt ?? now;
        Order order;
        if (draft is null)
        {
            order = Order.CreateCompleted(
                codes[0],
                codes[1],
                command.Order.ClientOrderId,
                command.PaymentAttemptId,
                content,
                command.ExpectedAmountDue,
                parts,
                debtor,
                actor.UserId,
                completedAt);
            orders.Add(order);
        }
        else
        {
            order = draft;
            orders.RemoveLines(order.CompleteDraft(codes[0], command.PaymentAttemptId, content, command.ExpectedAmountDue, parts, debtor, actor.UserId, completedAt));
        }

        if (offline is not null)
        {
            order.MarkOffline(offline.DeviceId, offline.LastConnectedAt, offline.TemporaryCode, now);
        }

        // Lưu để có id khoản thanh toán cho phiếu thu (9.3: phiếu BAN_HANG trỏ tới khoản thanh toán) và id hoá đơn cho biến động kho
        await unitOfWork.SaveChangesAsync(transactionToken);
        await orderStock.TakeOutAsync(order, transactionToken);
        for (var index = 0; index < order.Payments.Count; index++)
        {
            var payment = order.Payments[index];
            fundEntries.Add(FundEntry.ForSale(
                receiptCodes[index],
                payment.FundId,
                order.Id,
                payment.Id,
                payment.Amount,
                order.InvoiceCode!,
                actor.UserId,
                order.CompletedAt!.Value));
        }

        return order;
    }
}
