using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Application.Receivables;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Thùng rác của hoá đơn (F54, 6.1 quy tắc 23; chỉ cấp cao nhất và quản trị, Api kiểm tra vai trò). Xoá thì doanh thu, phiếu quỹ,
/// công nợ và kho như chưa từng có hoá đơn; khác với huỷ, không có phiếu hoàn tiền. Khôi phục được trong 30 ngày.
/// </summary>
public sealed class InvoiceTrashService(
    IUnitOfWork unitOfWork,
    ICarWashRowLocks carWashLocks,
    IOrderRepository orders,
    IDebtReceiptRepository debtReceipts,
    IFundEntryRepository fundEntries,
    OrderStock orderStock,
    ISalesQueries salesQueries,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public Task<IReadOnlyList<DeletedInvoice>> ListAsync(CancellationToken cancellationToken) =>
        salesQueries.ListDeletedInvoicesAsync(timeProvider.GetUtcNow() - Order.TrashRetention, cancellationToken);

    /// <param name="confirmedCode">Mã hoá đơn người dùng gõ lại.</param>
    public Task MoveToTrashAsync(long orderId, string? confirmedCode, SalesActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var invoice = await LockAsync(orderId, transactionToken);
                if (invoice.DeletedAt is not null)
                {
                    // Gửi lại khi mạng chậm: đã xoá rồi thì thôi
                    return;
                }

                var now = timeProvider.GetUtcNow();
                invoice.MoveToTrash(actor.UserId, now);
                if (!string.Equals(confirmedCode?.Trim(), invoice.InvoiceCode, StringComparison.OrdinalIgnoreCase))
                {
                    throw SalesErrors.InvoiceCodeMismatch();
                }

                var (receipts, entries) = await LockDocumentsAsync(invoice, transactionToken);
                if (receipts.FirstOrDefault(receipt => receipt.Allocations.Any(allocation => allocation.OrderId != orderId)) is { } shared)
                {
                    throw SalesErrors.InvoiceSharesReceipt(shared.Code);
                }

                foreach (var receipt in receipts)
                {
                    receipt.MoveToTrash(now);
                }

                foreach (var entry in entries)
                {
                    entry.MoveToTrash(now);
                }

                // Hoá đơn đã huỷ thì hàng đã trở lại kho từ lúc huỷ
                if (invoice.Status == OrderStatus.Completed)
                {
                    await orderStock.PutBackAsync(orderId, now, transactionToken);
                }

                auditLogger.Log(SalesAudit.TrashInvoiceAction, SalesAudit.OrdersTable, orderId, ValuesOf(invoice, entries), null);
            },
            cancellationToken);

    public Task RestoreAsync(long orderId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var invoice = await LockAsync(orderId, transactionToken);
                if (invoice.DeletedAt is null)
                {
                    return;
                }

                var now = timeProvider.GetUtcNow();
                invoice.RestoreFromTrash(now);
                var (receipts, entries) = await LockDocumentsAsync(invoice, transactionToken);
                foreach (var receipt in receipts)
                {
                    receipt.RestoreFromTrash(now);
                }

                foreach (var entry in entries)
                {
                    entry.RestoreFromTrash(now);
                }

                if (invoice.Status == OrderStatus.Completed)
                {
                    await orderStock.TakeOutAgainAsync(orderId, now, transactionToken);
                }

                auditLogger.Log(SalesAudit.RestoreInvoiceAction, SalesAudit.OrdersTable, orderId, null, ValuesOf(invoice, entries));
            },
            cancellationToken);

    private async Task<Order> LockAsync(long orderId, CancellationToken transactionToken)
    {
        await carWashLocks.LockOrderAsync(orderId, transactionToken);
        return await orders.FindIncludingDeletedAsync(orderId, transactionToken) ?? throw SalesErrors.OrderNotFound();
    }

    // Đã khoá đơn nên phiếu thu nợ của đơn không đổi: thu nợ, huỷ phiếu đều khoá đơn trước. Khoá tiếp theo bậc 4, 5
    private async Task<(IReadOnlyList<DebtReceipt> Receipts, IReadOnlyList<FundEntry> Entries)> LockDocumentsAsync(
        Order invoice, CancellationToken transactionToken)
    {
        var receipts = await debtReceipts.ListOfInvoiceAsync(invoice.Id, transactionToken);
        foreach (var receipt in receipts)
        {
            await carWashLocks.LockDebtReceiptAsync(receipt.Id, transactionToken);
        }

        var entryIds = await fundEntries.ListIdsOfInvoiceAsync(invoice.Id, [.. receipts.Select(receipt => receipt.Id)], transactionToken);
        await carWashLocks.LockFundEntriesAsync(entryIds, transactionToken);
        if (invoice.CustomerId is { } customerId)
        {
            await carWashLocks.LockCustomerAsync(customerId, transactionToken);
        }

        return (receipts, await fundEntries.ListForChangeAsync(entryIds, transactionToken));
    }

    private static object ValuesOf(Order invoice, IReadOnlyList<FundEntry> entries) => new
    {
        invoice.InvoiceCode,
        Status = OrderStatuses.From(invoice.Status),
        invoice.AmountDue,
        invoice.DebtAmount,
        FundEntryCodes = string.Join(", ", entries.Select(entry => entry.Code)),
    };
}

/// <param name="RestorableUntil">Sau lúc này không khôi phục được nữa.</param>
public sealed record DeletedInvoice(
    long Id,
    string InvoiceCode,
    string? LicensePlate,
    string? CustomerName,
    long AmountDue,
    DateTimeOffset CompletedAt,
    DateTimeOffset DeletedAt,
    string DeletedByName,
    DateTimeOffset RestorableUntil);
