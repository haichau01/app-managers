using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

public interface ICategoryRepository
{
    /// <summary>Mọi danh mục của mảng, có theo dõi để sửa. Gọi sau khi đã khoá cây danh mục.</summary>
    Task<IReadOnlyList<Category>> ListForChangeAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Mọi danh mục của mảng, không theo dõi để sửa.</summary>
    Task<IReadOnlyList<Category>> ListAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    void Add(Category category);

    void Remove(Category category);
}
