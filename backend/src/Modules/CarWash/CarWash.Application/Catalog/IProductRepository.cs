using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

public interface IProductRepository
{
    /// <summary>Mọi sản phẩm của mảng, kể cả ngừng bán, theo thứ tự id. Không theo dõi để sửa.</summary>
    Task<IReadOnlyList<Product>> ListAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Id các sản phẩm của mảng đã có trong đơn, ở mọi trạng thái đơn (M11: Xoá chỉ hiện khi chưa có).</summary>
    Task<IReadOnlySet<long>> ListIdsWithSalesAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Không theo dõi để sửa.</summary>
    Task<Product?> FindAsync(long productId, CancellationToken cancellationToken);

    /// <summary>Khoá dòng sản phẩm (bậc 6, FOR NO KEY UPDATE) rồi đọc để sửa. Gọi trong transaction.</summary>
    Task<Product?> FindForUpdateAsync(long productId, CancellationToken cancellationToken);

    /// <summary>Có dòng đơn nào dùng sản phẩm này, ở mọi trạng thái đơn (F06).</summary>
    Task<bool> HasSalesAsync(long productId, CancellationToken cancellationToken);

    void Add(Product product);

    void Remove(Product product);
}
