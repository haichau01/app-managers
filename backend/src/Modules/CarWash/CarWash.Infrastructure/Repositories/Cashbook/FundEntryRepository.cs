using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Cashbook;

internal sealed class FundEntryRepository(AppDbContext dbContext) : IFundEntryRepository
{
    public void Add(FundEntry entry) => dbContext.Set<FundEntry>().Add(entry);

    public async Task<IReadOnlyList<FundEntry>> ListByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        await dbContext.Set<FundEntry>()
            .Where(entry => entry.IdempotencyKey == idempotencyKey)
            .OrderBy(entry => entry.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<long>> ListDocumentEntryIdsAsync(long fundEntryId, CancellationToken cancellationToken)
    {
        var entry = await dbContext.Set<FundEntry>()
            .AsNoTracking()
            .Where(candidate => candidate.Id == fundEntryId)
            .Select(candidate => new { candidate.Code, candidate.Kind })
            .SingleOrDefaultAsync(cancellationToken);
        if (entry is null)
        {
            return [];
        }

        if (entry.Kind != FundEntryKind.FundTransfer)
        {
            return [fundEntryId];
        }

        // Hai đầu của một lần chuyển quỹ cùng mã CQ (mục 9.3)
        return await dbContext.Set<FundEntry>()
            .Where(candidate => candidate.Kind == FundEntryKind.FundTransfer && candidate.Code == entry.Code)
            .OrderBy(candidate => candidate.Id)
            .Select(candidate => candidate.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<long>> ListIdsOfInvoiceAsync(
        long orderId, IReadOnlyCollection<long> debtReceiptIds, CancellationToken cancellationToken)
    {
        var receiptIds = debtReceiptIds.ToList();
        return await dbContext.Set<FundEntry>()
            .IgnoreQueryFilters()
            .Where(entry => entry.Status == DocumentStatus.Active
                && (entry.OrderId == orderId || (entry.DebtReceiptId != null && receiptIds.Contains(entry.DebtReceiptId.Value))))
            .OrderBy(entry => entry.Id)
            .Select(entry => entry.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<long?> FindIdByDebtReceiptAsync(long debtReceiptId, CancellationToken cancellationToken) =>
        dbContext.Set<FundEntry>()
            .Where(entry => entry.DebtReceiptId == debtReceiptId)
            .Select(entry => (long?)entry.Id)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<long?> FindIdByStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken) =>
        dbContext.Set<FundEntry>()
            .Where(entry => entry.StockDocumentId == stockDocumentId)
            .Select(entry => (long?)entry.Id)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<FundEntry>> ListForChangeAsync(IReadOnlyCollection<long> fundEntryIds, CancellationToken cancellationToken) =>
        await dbContext.Set<FundEntry>()
            .IgnoreQueryFilters()
            .Where(entry => fundEntryIds.Contains(entry.Id))
            .OrderBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
}
