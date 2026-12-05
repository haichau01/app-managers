namespace CarWash.Application.Abstractions;

/// <summary>
/// Khoá dòng của module, giữ đến hết transaction. Use case lấy khoá theo thứ tự ở mục 5 thiết kế source base:
/// mã chống trùng (IRowLocks) → đơn → phiếu → khách → sản phẩm theo id. Khoá trước rồi mới nạp entity.
/// </summary>
public interface ICarWashRowLocks
{
    /// <summary>Bậc 3: khoá một đơn (FOR UPDATE, 16.2). Id không có thì bỏ qua; use case tự báo không tìm thấy khi nạp.</summary>
    Task LockOrderAsync(long orderId, CancellationToken cancellationToken);

    /// <summary>Bậc 5: khoá một khách. Id không có thì bỏ qua; use case tự báo không tìm thấy khi nạp.</summary>
    Task LockCustomerAsync(long customerId, CancellationToken cancellationToken);

    /// <summary>
    /// Bậc 6: khoá các sản phẩm trong một câu lệnh, theo thứ tự id, để hai việc khoá cùng nhóm sản phẩm không chờ nhau.
    /// Id không có thì bỏ qua; use case tự báo không tìm thấy khi nạp.
    /// </summary>
    Task LockProductsAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken);
}
