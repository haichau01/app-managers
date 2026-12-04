using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;

namespace CarWash.Infrastructure.Repositories.Catalog;

internal sealed class ProductRepository(AppDbContext dbContext) : IProductRepository
{
    public void Add(Product product) => dbContext.Set<Product>().Add(product);
}
