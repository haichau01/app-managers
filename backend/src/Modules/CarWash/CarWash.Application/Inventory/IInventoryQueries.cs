using CarWash.Domain.Common;

namespace CarWash.Application.Inventory;

/// <summary>Phần đọc của kho (M23, lịch sử nhập xuất, chi tiết phiếu kho). Không theo dõi để sửa.</summary>
public interface IInventoryQueries
{
    /// <summary>Hàng đang theo dõi kho của mảng, theo mã.</summary>
    Task<StockOverview> GetStockAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    Task<bool> ProductExistsAsync(BusinessLine businessLine, long productId, CancellationToken cancellationToken);

    /// <summary>Biến động của một hàng, mới nhất trước, theo trang (từ 1).</summary>
    Task<StockMovementPage> ListMovementsAsync(long productId, int page, CancellationToken cancellationToken);

    /// <summary>Một phiếu kho; trống nếu không có.</summary>
    Task<StockDocumentDetail?> FindStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken);
}
