namespace CarWash.Application.Sales;

/// <summary>Phần đọc của đơn hàng. Không theo dõi để sửa. Quyền theo ngày của thu ngân kiểm tra ở <see cref="OrderViewService"/>.</summary>
public interface ISalesQueries
{
    Task<OrderDetail?> FindOrderAsync(long orderId, CancellationToken cancellationToken);
}
