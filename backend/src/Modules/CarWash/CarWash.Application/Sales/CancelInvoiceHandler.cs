using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Huỷ hoá đơn và Huỷ và tạo lại (F24, mục 4.4; chỉ chủ tiệm, Api kiểm tra vai trò). Loại khỏi doanh thu ngày bán, tạo phiếu
/// chi hoàn tiền ngày huỷ ở đúng quỹ đã nhận, giữ đơn và phiếu thu cũ. Hai máy cùng huỷ: chỉ huỷ một lần (N33).
/// </summary>
public sealed class CancelInvoiceHandler(
    IUnitOfWork unitOfWork,
    ICarWashRowLocks carWashLocks,
    IOrderRepository orders,
    SoldProducts soldProducts,
    IFundEntryRepository fundEntries,
    ICodeGenerator codeGenerator,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public const string CancelInvoiceAction = "CANCEL_INVOICE";
    public const string RecreateInvoiceAction = "RECREATE_INVOICE";

    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task CancelAsync(long orderId, string reason, SalesActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var invoice = await LockInvoiceAsync(orderId, transactionToken);
                var codes = await codeGenerator.IssueAsync(RefundPrefixes(invoice), transactionToken);
                CancelWithRefunds(invoice, reason, codes, actor, timeProvider.GetUtcNow());
            },
            cancellationToken);

    /// <summary>Trong cùng một thao tác: huỷ hoá đơn cũ và tạo đơn lưu tạm mới (4.4, bước 2).</summary>
    /// <returns>Id của đơn lưu tạm mới, để app mở ở M04.</returns>
    public Task<long> CancelAndRecreateAsync(long orderId, string reason, SalesActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var invoice = await LockInvoiceAsync(orderId, transactionToken);

                // Bậc 6: khoá sản phẩm của các dòng sẽ chép, rồi mới nạp
                var productIds = invoice.Lines.Select(line => line.ProductId).Distinct().ToList();
                await carWashLocks.LockProductsAsync(productIds, transactionToken);
                var products = await soldProducts.LoadAsync(CurrentBusinessLine, productIds, transactionToken);

                // Bậc 8: mọi mã cấp một lần
                var codes = await codeGenerator.IssueAsync([Order.OrderCodePrefix, .. RefundPrefixes(invoice)], transactionToken);
                var now = timeProvider.GetUtcNow();
                CancelWithRefunds(invoice, reason, [.. codes.Skip(1)], actor, now);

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
                    RecreateInvoiceAction,
                    CancelDraftHandler.OrdersTable,
                    invoice.Id,
                    null,
                    new { invoice.InvoiceCode, NewOrderId = recreated.Id, NewOrderCode = recreated.OrderCode });
                return recreated.Id;
            },
            cancellationToken);

    private static string[] RefundPrefixes(Order invoice) =>
        [.. Enumerable.Repeat(FundEntry.PaymentVoucherCodePrefix, invoice.Payments.Count)];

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

    private void CancelWithRefunds(Order invoice, string reason, IReadOnlyList<string> refundCodes, SalesActor actor, DateTimeOffset now)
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

        auditLogger.Log(
            CancelInvoiceAction,
            CancelDraftHandler.OrdersTable,
            invoice.Id,
            new { Status = OrderStatuses.Completed },
            new { invoice.InvoiceCode, Status = OrderStatuses.Cancelled, invoice.CancelReason, RefundAmount = invoice.Payments.Sum(payment => payment.Amount) });
    }
}
