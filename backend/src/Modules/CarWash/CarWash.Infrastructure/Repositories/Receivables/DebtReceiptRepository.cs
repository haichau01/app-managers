using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Receivables;
using CarWash.Domain.Receivables;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Receivables;

internal sealed class DebtReceiptRepository(AppDbContext dbContext) : IDebtReceiptRepository
{
    public void Add(DebtReceipt receipt) => dbContext.Set<DebtReceipt>().Add(receipt);

    public Task<DebtReceipt?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        dbContext.Set<DebtReceipt>()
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
}
