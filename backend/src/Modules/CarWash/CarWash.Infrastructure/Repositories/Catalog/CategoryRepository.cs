using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Catalog;

internal sealed class CategoryRepository(AppDbContext dbContext) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> ListForChangeAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        await dbContext.Set<Category>()
            .Where(category => category.BusinessLine == businessLine)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CategorySummary>> ListSummariesAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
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

    public Task<int> CountProductsAsync(long categoryId, CancellationToken cancellationToken) =>
        dbContext.Set<Product>().CountAsync(product => product.CategoryId == categoryId, cancellationToken);

    public Task<bool> HasSalesAsync(long categoryId, CancellationToken cancellationToken) =>
        dbContext.Set<OrderLine>().AnyAsync(
            line => line.CategoryId == categoryId || line.ParentCategoryId == categoryId,
            cancellationToken);

    public void Add(Category category) => dbContext.Set<Category>().Add(category);

    public void Remove(Category category) => dbContext.Set<Category>().Remove(category);
}
