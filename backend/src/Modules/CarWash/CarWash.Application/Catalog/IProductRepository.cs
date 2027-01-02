using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

public interface IProductRepository
{
    /// <summary>Mọi hàng hoá của mảng, kể cả ngừng bán, trừ hàng đã xoá, theo thứ tự id. Không theo dõi để sửa.</summary>
    Task<IReadOnlyList<Product>> ListAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Hàng đã xoá thì như không có. Không theo dõi để sửa.</summary>
    Task<Product?> FindAsync(long productId, CancellationToken cancellationToken);

    /// <summary>Hàng đã xoá thì như không có. Có theo dõi để sửa. Gọi sau khi đã khoá hàng hoá (<see cref="Abstractions.ICarWashRowLocks.LockProductsAsync"/>).</summary>
    Task<Product?> FindForChangeAsync(long productId, CancellationToken cancellationToken);

    /// <summary>Các hàng hoá theo id, kể cả hàng đã xoá còn nằm trong đơn; không theo dõi để sửa. Gọi sau khi đã khoá hàng hoá nếu dùng để ghi.</summary>
    Task<IReadOnlyList<Product>> ListByIdsAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken);

    /// <summary>Các hàng hoá theo id, kể cả hàng đã xoá còn nằm trong đơn, phiếu kho; có theo dõi để sửa. Gọi sau khi đã khoá hàng hoá.</summary>
    Task<IReadOnlyList<Product>> ListForChangeAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken);

    void Add(Product product);

    void Remove(Product product);
}
