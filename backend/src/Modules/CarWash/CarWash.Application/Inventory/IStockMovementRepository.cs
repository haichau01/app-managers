using CarWash.Domain.Inventory;

namespace CarWash.Application.Inventory;

/// <summary>Biến động kho chỉ thêm, không sửa, không xoá (mục 9.3).</summary>
public interface IStockMovementRepository
{
    void Add(StockMovement movement);

    /// <summary>Mọi biến động của một hoá đơn, theo thứ tự id. Không theo dõi để sửa.</summary>
    Task<IReadOnlyList<StockMovement>> ListOfOrderAsync(long orderId, CancellationToken cancellationToken);
}
