using CarWash.Domain.Inventory;

namespace CarWash.Application.Inventory;

/// <summary>Biến động kho chỉ thêm, không sửa, không xoá (mục 9.3).</summary>
public interface IStockMovementRepository
{
    void Add(StockMovement movement);

    /// <summary>Biến động bán của một hoá đơn, theo thứ tự id. Không theo dõi để sửa.</summary>
    Task<IReadOnlyList<StockMovement>> ListSalesOfOrderAsync(long orderId, CancellationToken cancellationToken);
}
