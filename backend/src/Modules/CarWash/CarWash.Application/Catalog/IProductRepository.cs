using CarWash.Domain.Catalog;

namespace CarWash.Application.Catalog;

public interface IProductRepository
{
    void Add(Product product);
}
