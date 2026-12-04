using CarWash.Domain.Catalog;

namespace CarWash.Application.Catalog;

public interface ICategoryRepository
{
    void Add(Category category);
}
