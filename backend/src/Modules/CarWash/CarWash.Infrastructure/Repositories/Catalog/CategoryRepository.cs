using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Catalog;

internal sealed class CategoryRepository(AppDbContext dbContext) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> ListForChangeAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        await dbContext.Set<Category>()
            .Where(category => category.BusinessLine == businessLine)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Category>> ListAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        await dbContext.Set<Category>().AsNoTracking().Where(category => category.BusinessLine == businessLine).ToListAsync(cancellationToken);

    public void Add(Category category) => dbContext.Set<Category>().Add(category);

    public void Remove(Category category) => dbContext.Set<Category>().Remove(category);
}
