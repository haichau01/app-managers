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
        await InBusinessLine(businessLine)
            .AsNoTracking()
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);

    // Tra chỉ mục dòng đơn theo từng sản phẩm, không đọc cả bảng dòng đơn vốn lớn dần theo số hoá đơn
    public async Task<IReadOnlySet<long>> ListIdsWithSalesAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        (await InBusinessLine(businessLine)
            .Where(product => dbContext.Set<OrderLine>().Any(line => line.ProductId == product.Id))
            .Select(product => product.Id)
            .ToListAsync(cancellationToken)).ToHashSet();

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

    private IQueryable<Product> InBusinessLine(BusinessLine businessLine) =>
        dbContext.Set<Product>().Where(product => dbContext.Set<Category>()
            .Any(category => category.Id == product.CategoryId && category.BusinessLine == businessLine));

    private void EnsureInTransaction()
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khoá dòng sản phẩm phải gọi trong transaction.");
        }
    }
}
