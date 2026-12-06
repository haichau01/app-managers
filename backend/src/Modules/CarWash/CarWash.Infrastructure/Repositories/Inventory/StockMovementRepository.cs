using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Inventory;
using CarWash.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Inventory;

internal sealed class StockMovementRepository(AppDbContext dbContext) : IStockMovementRepository
{
    public void Add(StockMovement movement) => dbContext.Set<StockMovement>().Add(movement);

    public async Task<IReadOnlyList<StockMovement>> ListSalesOfOrderAsync(long orderId, CancellationToken cancellationToken) =>
        await dbContext.Set<StockMovement>()
            .AsNoTracking()
            .Where(movement => movement.OrderId == orderId && movement.Kind == StockMovementKind.Sale)
            .OrderBy(movement => movement.Id)
            .ToListAsync(cancellationToken);
}
