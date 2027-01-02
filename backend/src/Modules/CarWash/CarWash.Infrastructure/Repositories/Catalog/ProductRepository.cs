using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Catalog;

internal sealed class ProductRepository(AppDbContext dbContext) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> ListAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        await dbContext.Set<Product>()
            .AsNoTracking()
            .Where(product => product.DeletedAt == null)
            .Where(product => dbContext.Set<Category>()
                .Any(category => category.Id == product.CategoryId && category.BusinessLine == businessLine))
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);

    public Task<Product?> FindAsync(long productId, CancellationToken cancellationToken) =>
        dbContext.Set<Product>().AsNoTracking()
            .SingleOrDefaultAsync(product => product.Id == productId && product.DeletedAt == null, cancellationToken);

    public Task<Product?> FindForChangeAsync(long productId, CancellationToken cancellationToken) =>
        dbContext.Set<Product>().SingleOrDefaultAsync(product => product.Id == productId && product.DeletedAt == null, cancellationToken);

    public async Task<IReadOnlyList<Product>> ListByIdsAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken) =>
        await dbContext.Set<Product>().AsNoTracking().Where(product => productIds.Contains(product.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Product>> ListForChangeAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken) =>
        await dbContext.Set<Product>().Where(product => productIds.Contains(product.Id)).ToListAsync(cancellationToken);

    public void Add(Product product) => dbContext.Set<Product>().Add(product);

    public void Remove(Product product) => dbContext.Set<Product>().Remove(product);
}
