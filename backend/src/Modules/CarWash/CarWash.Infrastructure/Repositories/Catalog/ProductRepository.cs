using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Catalog;

internal sealed class ProductRepository(AppDbContext dbContext) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> ListAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        await dbContext.Set<Product>()
            .AsNoTracking()
            .Where(product => dbContext.Set<Category>()
                .Any(category => category.Id == product.CategoryId && category.BusinessLine == businessLine))
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<long>> ListIdsWithSalesAsync(CancellationToken cancellationToken) =>
        (await dbContext.Set<OrderLine>().Select(line => line.ProductId).Distinct().ToListAsync(cancellationToken)).ToHashSet();

    public Task<Product?> FindAsync(long productId, CancellationToken cancellationToken) =>
        dbContext.Set<Product>().AsNoTracking().SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);

    public Task<Product?> FindForUpdateAsync(long productId, CancellationToken cancellationToken)
    {
        EnsureInTransaction();

        // FOR NO KEY UPDATE (bậc 6, mục 5 thiết kế source base): không chặn kiểm tra khoá ngoại khi máy khác ghi dòng đơn
        return dbContext.Set<Product>()
            .FromSql($"SELECT * FROM products WHERE id = {productId} FOR NO KEY UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<bool> HasSalesAsync(long productId, CancellationToken cancellationToken) =>
        dbContext.Set<OrderLine>().AnyAsync(line => line.ProductId == productId, cancellationToken);

    public void Add(Product product) => dbContext.Set<Product>().Add(product);

    public void Remove(Product product) => dbContext.Set<Product>().Remove(product);

    private void EnsureInTransaction()
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khoá dòng sản phẩm phải gọi trong transaction.");
        }
    }
}
