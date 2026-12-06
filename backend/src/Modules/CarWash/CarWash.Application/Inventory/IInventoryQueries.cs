using CarWash.Application.Common;
using CarWash.Domain.Common;

namespace CarWash.Application.Inventory;

/// <summary>Phần đọc của kho (M23, lịch sử nhập xuất, chi tiết phiếu kho). Không theo dõi để sửa.</summary>
public interface IInventoryQueries
{
    Task<StockListPage> ListStockAsync(BusinessLine businessLine, StockListFilter filter, CancellationToken cancellationToken);

    Task<bool> ProductExistsAsync(BusinessLine businessLine, long productId, CancellationToken cancellationToken);

    /// <summary>Biến động của một hàng, mới nhất trước, theo trang (từ 1).</summary>
    Task<StockMovementPage> ListMovementsAsync(long productId, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Một phiếu kho; trống nếu không có.</summary>
    Task<StockDocumentDetail?> FindStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken);
}
