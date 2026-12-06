namespace CarWash.Application.Abstractions;

/// <summary>
/// Khoá dòng của module, giữ đến hết transaction. Use case lấy khoá theo thứ tự ở mục 5 thiết kế source base:
/// mã chống trùng (IRowLocks) → đơn → phiếu → khách → sản phẩm theo id. Khoá trước rồi mới nạp entity.
/// </summary>
public interface ICarWashRowLocks
{
    /// <summary>Bậc 3: khoá một đơn (FOR UPDATE, 16.2). Id không có thì bỏ qua; use case tự báo không tìm thấy khi nạp.</summary>
    Task LockOrderAsync(long orderId, CancellationToken cancellationToken);

    /// <summary>
    /// Bậc 3: khoá nhiều đơn (FOR UPDATE) trong một câu lệnh, theo thứ tự id, như thu nợ trừ vào nhiều hoá đơn. Id không có
    /// thì bỏ qua.
    /// </summary>
    Task LockOrdersAsync(IReadOnlyCollection<long> orderIds, CancellationToken cancellationToken);

    /// <summary>Bậc 4: khoá một phiếu thu nợ (FOR NO KEY UPDATE), sau các hoá đơn nó trừ vào. Id không có thì bỏ qua.</summary>
    Task LockDebtReceiptAsync(long debtReceiptId, CancellationToken cancellationToken);

    /// <summary>Bậc 4: khoá một phiếu kho (FOR NO KEY UPDATE). Id không có thì bỏ qua.</summary>
    Task LockStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken);

    /// <summary>
    /// Bậc 4: khoá các dòng của một phiếu quỹ (hai đầu chuyển quỹ) trong một câu lệnh, theo id, rồi mới đọc trạng thái.
    /// </summary>
    Task LockFundEntriesAsync(IReadOnlyCollection<long> fundEntryIds, CancellationToken cancellationToken);

    /// <summary>Bậc 5: khoá một khách. Id không có thì bỏ qua; use case tự báo không tìm thấy khi nạp.</summary>
    Task LockCustomerAsync(long customerId, CancellationToken cancellationToken);

    /// <summary>
    /// Bậc 6: khoá các sản phẩm trong một câu lệnh, theo thứ tự id, để hai việc khoá cùng nhóm sản phẩm không chờ nhau.
    /// Id không có thì bỏ qua; use case tự báo không tìm thấy khi nạp.
    /// </summary>
    Task LockProductsAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken);

    /// <summary>
    /// Thanh toán khoá chia sẻ các hình thức đang dùng (FOR KEY SHARE) trước khi đọc loại và tài khoản, để không chạy đua với
    /// việc chủ tiệm đổi loại hình thức (M20: đã thu tiền thì không đổi loại). Nhiều lần thanh toán không chờ nhau.
    /// </summary>
    Task LockPaymentMethodsForUseAsync(IReadOnlyCollection<long> paymentMethodIds, CancellationToken cancellationToken);

    /// <summary>
    /// Sửa hình thức khoá riêng dòng đó (FOR UPDATE), chờ các lần thanh toán đang dùng nó xong, rồi mới xem đã có khoản thu
    /// chưa. Gọi sau khoá cài đặt quỹ.
    /// </summary>
    Task LockPaymentMethodForChangeAsync(long paymentMethodId, CancellationToken cancellationToken);
}
