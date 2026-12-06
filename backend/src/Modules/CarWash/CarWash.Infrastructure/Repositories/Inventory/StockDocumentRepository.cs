using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Inventory;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Inventory;

internal sealed class StockDocumentRepository(AppDbContext dbContext) : IStockDocumentRepository
{
    public void Add(StockDocument document) => dbContext.Set<StockDocument>().Add(document);

    public Task<StockDocument?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        dbContext.Set<StockDocument>()
            .AsNoTracking()
            .Include(document => document.Lines.OrderBy(line => line.Id))
            .SingleOrDefaultAsync(document => document.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<StockDocument?> FindForChangeAsync(long stockDocumentId, CancellationToken cancellationToken) =>
        dbContext.Set<StockDocument>()
            .Include(document => document.Lines.OrderBy(line => line.Id))
            .SingleOrDefaultAsync(document => document.Id == stockDocumentId, cancellationToken);

    public async Task<IReadOnlySet<long>> ListProductIdsAlreadyOpenedAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken)
    {
        var opened = await (
                from movement in dbContext.Set<StockMovement>()
                join product in dbContext.Set<Product>() on movement.ProductId equals product.Id
                where productIds.Contains(movement.ProductId)
                    && product.StockTrackedSince != null
                    && movement.CreatedAt >= product.StockTrackedSince
                    && (movement.Kind == StockMovementKind.Opening
                        || (movement.Kind == StockMovementKind.Purchase
                            && dbContext.Set<StockDocument>().Any(document =>
                                document.Id == movement.StockDocumentId && document.Status == DocumentStatus.Active)))
                select movement.ProductId)
            .Distinct()
            .ToListAsync(cancellationToken);
        return opened.ToHashSet();
    }
}
