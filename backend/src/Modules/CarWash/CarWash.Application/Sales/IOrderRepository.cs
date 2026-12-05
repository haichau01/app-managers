using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

public interface IOrderRepository
{
    /// <summary>Id đơn có mã chống trùng này, để khoá trước khi nạp. Gọi sau khi đã khoá mã chống trùng.</summary>
    Task<long?> FindIdByClientOrderIdAsync(string clientOrderId, CancellationToken cancellationToken);

    /// <summary>Đơn kèm dòng hàng, có theo dõi để sửa. Gọi sau khi đã khoá đơn.</summary>
    Task<Order?> FindForChangeAsync(long orderId, CancellationToken cancellationToken);

    void Add(Order order);

    /// <summary>Xoá dòng cũ khi lưu tạm lại (<see cref="Order.ReplaceDraft"/>); khoá ngoại không xoá dây chuyền.</summary>
    void RemoveLines(IReadOnlyList<OrderLine> lines);
}
