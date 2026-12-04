using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;

namespace CarWash.Infrastructure.Repositories.Catalog;

internal sealed class CategoryRepository(AppDbContext dbContext) : ICategoryRepository
{
    public void Add(Category category) => dbContext.Set<Category>().Add(category);
}
