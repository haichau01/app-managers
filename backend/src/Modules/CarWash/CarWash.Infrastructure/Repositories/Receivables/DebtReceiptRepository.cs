using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Receivables;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Receivables;

internal sealed class DebtReceiptRepository(AppDbContext dbContext) : IDebtReceiptRepository
{
    public void Add(DebtReceipt receipt) => dbContext.Set<DebtReceipt>().Add(receipt);

    public Task<DebtReceipt?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        dbContext.Set<DebtReceipt>()
            .IgnoreQueryFilters()
            .Include(receipt => receipt.Allocations)
            .SingleOrDefaultAsync(receipt => receipt.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<IReadOnlyList<long>> ListOwedOrderIdsAsync(long customerId, CancellationToken cancellationToken) =>
        await InvoiceDebts.Of(dbContext, customerId).Select(debt => debt.OrderId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InvoiceDebt>> ListInvoiceDebtsAsync(
        long customerId,
        IReadOnlyCollection<long> orderIds,
        CancellationToken cancellationToken)
    {
        var ids = orderIds.ToList();
        var rows = await InvoiceDebts.Of(dbContext, customerId).Where(debt => ids.Contains(debt.OrderId)).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new InvoiceDebt(row.OrderId, row.CompletedAt, row.Remaining))];
    }

    public async Task<long> RemainingDebtAsync(long customerId, CancellationToken cancellationToken) =>
        await InvoiceDebts.Of(dbContext, customerId).SumAsync(debt => (long?)debt.Remaining, cancellationToken) ?? 0;

    public async Task<IReadOnlyList<long>?> ListAllocatedOrderIdsAsync(long debtReceiptId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Set<DebtReceipt>().AnyAsync(receipt => receipt.Id == debtReceiptId, cancellationToken))
        {
            return null;
        }

        return await dbContext.Set<DebtAllocation>()
            .Where(allocation => allocation.DebtReceiptId == debtReceiptId)
            .Select(allocation => allocation.OrderId)
            .ToListAsync(cancellationToken);
    }

    public Task<DebtReceipt?> FindForChangeAsync(long debtReceiptId, CancellationToken cancellationToken) =>
        dbContext.Set<DebtReceipt>()
            .Include(receipt => receipt.Allocations)
            .SingleOrDefaultAsync(receipt => receipt.Id == debtReceiptId, cancellationToken);

    public async Task<IReadOnlyList<DebtReceipt>> ListOfInvoiceAsync(long orderId, CancellationToken cancellationToken) =>
        await dbContext.Set<DebtReceipt>()
            .IgnoreQueryFilters()
            .Include(receipt => receipt.Allocations)
            .Where(receipt => receipt.Status == DocumentStatus.Active && receipt.Allocations.Any(allocation => allocation.OrderId == orderId))
            .OrderBy(receipt => receipt.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<long>> ListCancelledOrderIdsAsync(IReadOnlyCollection<long> orderIds, CancellationToken cancellationToken)
    {
        var ids = orderIds.ToList();
        return await dbContext.Set<Order>()
            .Where(order => ids.Contains(order.Id) && order.Status == OrderStatus.Cancelled)
            .Select(order => order.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CollectedDebt>> ListCollectedDebtsAsync(long orderId, CancellationToken cancellationToken)
    {
        var rows = await dbContext.Set<DebtAllocation>()
            .Where(allocation => allocation.OrderId == orderId)
            .Join(
                dbContext.Set<DebtReceipt>().Where(receipt => receipt.Status == DocumentStatus.Active),
                allocation => allocation.DebtReceiptId,
                receipt => receipt.Id,
                (allocation, receipt) => new { AllocationId = allocation.Id, receipt.FundId, allocation.Amount })
            .OrderBy(row => row.AllocationId)
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => new CollectedDebt(row.AllocationId, row.FundId, row.Amount))];
    }
}
