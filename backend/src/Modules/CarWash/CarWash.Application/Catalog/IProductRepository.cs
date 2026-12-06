using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

public interface IProductRepository
{
    /// <summary>Mọi sản phẩm của mảng, kể cả ngừng bán, theo thứ tự id. Không theo dõi để sửa.</summary>
    Task<IReadOnlyList<Product>> ListAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Không theo dõi để sửa.</summary>
    Task<Product?> FindAsync(long productId, CancellationToken cancellationToken);

    /// <summary>Có theo dõi để sửa. Gọi sau khi đã khoá sản phẩm (<see cref="Abstractions.ICarWashRowLocks.LockProductsAsync"/>).</summary>
    Task<Product?> FindForChangeAsync(long productId, CancellationToken cancellationToken);

    /// <summary>Các sản phẩm theo id, không theo dõi để sửa. Gọi sau khi đã khoá sản phẩm nếu dùng để ghi.</summary>
    Task<IReadOnlyList<Product>> ListByIdsAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken);

    /// <summary>Các sản phẩm theo id, có theo dõi để sửa. Gọi sau khi đã khoá sản phẩm.</summary>
    Task<IReadOnlyList<Product>> ListForChangeAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken);

    void Add(Product product);

    void Remove(Product product);
}
