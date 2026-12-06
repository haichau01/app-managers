using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Inventory;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class CatalogQueries(AppDbContext dbContext) : ICatalogQueries
{
    public async Task<IReadOnlyList<CategorySummary>> ListCategorySummariesAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        await dbContext.Set<Category>()
            .AsNoTracking()
            .Where(category => category.BusinessLine == businessLine)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Id)
            .Select(category => new CategorySummary(
                category.Id,
                category.ParentId,
                category.Name,
                category.SortOrder,
                category.IsHidden,
                dbContext.Set<Product>().Count(product => product.CategoryId == category.Id && product.Status == ProductStatus.OnSale)))
            .ToListAsync(cancellationToken);

    public Task<int> CountCategoryProductsAsync(long categoryId, CancellationToken cancellationToken) =>
        dbContext.Set<Product>().CountAsync(product => product.CategoryId == categoryId, cancellationToken);

    public Task<bool> CategoryHasSalesAsync(long categoryId, CancellationToken cancellationToken) =>
        dbContext.Set<OrderLine>().AnyAsync(
            line => line.CategoryId == categoryId || line.ParentCategoryId == categoryId,
            cancellationToken);

    // Tra chỉ mục dòng đơn theo từng sản phẩm, không đọc cả bảng dòng đơn vốn lớn dần theo số hoá đơn
    public async Task<IReadOnlySet<long>> ListProductIdsWithSalesAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        (await dbContext.Set<Product>()
            .Where(product => dbContext.Set<Category>()
                .Any(category => category.Id == product.CategoryId && category.BusinessLine == businessLine))
            .Where(product => dbContext.Set<OrderLine>().Any(line => line.ProductId == product.Id)
                || dbContext.Set<StockMovement>().Any(movement => movement.ProductId == product.Id))
            .Select(product => product.Id)
            .ToListAsync(cancellationToken)).ToHashSet();

    public async Task<bool> ProductHasSalesAsync(long productId, CancellationToken cancellationToken) =>
        await dbContext.Set<OrderLine>().AnyAsync(line => line.ProductId == productId, cancellationToken)
        || await dbContext.Set<StockMovement>().AnyAsync(movement => movement.ProductId == productId, cancellationToken);
}
