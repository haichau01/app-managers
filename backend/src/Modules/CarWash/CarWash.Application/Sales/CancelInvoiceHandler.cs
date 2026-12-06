using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Application.Receivables;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Huỷ hoá đơn và Huỷ và tạo lại (F24, mục 4.4; chỉ chủ tiệm, Api kiểm tra vai trò). Loại khỏi doanh thu ngày bán, tạo phiếu
/// chi hoàn tiền ngày huỷ ở đúng quỹ đã nhận, kể cả tiền thu nợ (6.5 quy tắc 5), giữ đơn và phiếu thu cũ. Hai máy cùng huỷ: chỉ huỷ một lần (N33). Hàng đã trừ kho thì cộng lại (6.6 quy tắc 4).
/// </summary>
public sealed class CancelInvoiceHandler(
    IUnitOfWork unitOfWork,
    ICarWashRowLocks carWashLocks,
    IOrderRepository orders,
    SoldProducts soldProducts,
    IFundEntryRepository fundEntries,
    IDebtReceiptRepository debtReceipts,
    OrderStock orderStock,
    ICodeGenerator codeGenerator,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task CancelAsync(long orderId, string reason, SalesActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var invoice = await LockInvoiceAsync(orderId, transactionToken);
                var collected = await debtReceipts.ListCollectedDebtsAsync(invoice.Id, transactionToken);
                var now = timeProvider.GetUtcNow();
                await orderStock.PutBackAsync(invoice.Id, now, transactionToken);
                var codes = await codeGenerator.IssueAsync(RefundPrefixes(invoice, collected), transactionToken);
                CancelWithRefunds(invoice, collected, reason, codes, actor, now);
            },
            cancellationToken);

    /// <summary>Trong cùng một thao tác: huỷ hoá đơn cũ và tạo đơn lưu tạm mới (4.4, bước 2).</summary>
    /// <returns>Id của đơn lưu tạm mới, để app mở ở M04.</returns>
    public Task<long> CancelAndRecreateAsync(long orderId, string reason, SalesActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var invoice = await LockInvoiceAsync(orderId, transactionToken);
                var collected = await debtReceipts.ListCollectedDebtsAsync(invoice.Id, transactionToken);

                // Bậc 6: khoá sản phẩm của các dòng sẽ chép, rồi mới nạp
                var productIds = invoice.Lines.Select(line => line.ProductId).Distinct().ToList();
                await carWashLocks.LockProductsAsync(productIds, transactionToken);
                var products = await soldProducts.LoadAsync(CurrentBusinessLine, productIds, transactionToken);
                var now = timeProvider.GetUtcNow();
                await orderStock.PutBackAsync(invoice.Id, now, transactionToken);

                // Bậc 8: mọi mã cấp một lần
                var codes = await codeGenerator.IssueAsync([Order.OrderCodePrefix, .. RefundPrefixes(invoice, collected)], transactionToken);
                CancelWithRefunds(invoice, collected, reason, [.. codes.Skip(1)], actor, now);

                var recreated = Order.RecreateFrom(
                    invoice,
                    codes[0],
                    Guid.NewGuid().ToString(),
                    products.ToDictionary(entry => entry.Key, entry => entry.Value.Snapshot),
                    actor.UserId,
                    now);
                orders.Add(recreated);
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(
                    SalesAudit.RecreateInvoiceAction,
                    SalesAudit.OrdersTable,
                    invoice.Id,
                    null,
                    new { invoice.InvoiceCode, NewOrderId = recreated.Id, NewOrderCode = recreated.OrderCode });
                return recreated.Id;
            },
            cancellationToken);

    // Một phiếu chi cho mỗi khoản thanh toán và mỗi phần thu nợ đã trừ vào hoá đơn (6.5 quy tắc 5)
    private static string[] RefundPrefixes(Order invoice, IReadOnlyList<CollectedDebt> collected) =>
        [.. Enumerable.Repeat(FundEntry.PaymentVoucherCodePrefix, invoice.Payments.Count + collected.Count)];

    private async Task<Order> LockInvoiceAsync(long orderId, CancellationToken transactionToken)
    {
        // Khoá xong mới đọc trạng thái (N33): máy kia đã huỷ thì không tạo phiếu chi lần hai
        await carWashLocks.LockOrderAsync(orderId, transactionToken);
        var order = await orders.FindForChangeAsync(orderId, transactionToken) ?? throw SalesErrors.OrderNotFound();
        return order.Status switch
        {
            OrderStatus.Completed => order,
            OrderStatus.Cancelled => throw SalesErrors.OrderAlreadyCancelled(),
            _ => throw SalesErrors.OrderNotCompleted(),
        };
    }

    private void CancelWithRefunds(
        Order invoice,
        IReadOnlyList<CollectedDebt> collected,
        string reason,
        IReadOnlyList<string> refundCodes,
        SalesActor actor,
        DateTimeOffset now)
    {
        invoice.CancelInvoice(actor.UserId, reason, now);
        for (var index = 0; index < invoice.Payments.Count; index++)
        {
            var payment = invoice.Payments[index];
            fundEntries.Add(FundEntry.ForRefund(
                refundCodes[index],
                payment.FundId,
                invoice.Id,
                payment.Id,
                payment.Amount,
                invoice.InvoiceCode!,
                actor.UserId,
                now));
        }

        for (var index = 0; index < collected.Count; index++)
        {
            var debt = collected[index];
            fundEntries.Add(FundEntry.ForDebtRefund(
                refundCodes[invoice.Payments.Count + index],
                debt.FundId,
                invoice.Id,
                debt.AllocationId,
                debt.Amount,
                invoice.InvoiceCode!,
                actor.UserId,
                now));
        }

        auditLogger.Log(
            SalesAudit.CancelInvoiceAction,
            SalesAudit.OrdersTable,
            invoice.Id,
            new { Status = OrderStatuses.Completed },
            new { invoice.InvoiceCode, Status = OrderStatuses.Cancelled, invoice.CancelReason, RefundAmount = invoice.Payments.Sum(payment => payment.Amount) + collected.Sum(debt => debt.Amount) });
    }
}
