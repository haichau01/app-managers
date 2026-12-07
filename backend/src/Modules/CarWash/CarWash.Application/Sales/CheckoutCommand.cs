namespace CarWash.Application.Sales;

/// <summary>
/// Một khoản khách trả ở M06. Khoản tiền mặt: <see cref="Amount"/> là tiền khách đưa. Chuyển khoản: <see cref="FundId"/> là
/// tài khoản người bán chọn; trống thì dùng tài khoản của hình thức, rồi tài khoản mặc định (9.3).
/// </summary>
public sealed record PaymentInput(long PaymentMethodId, long? FundId, long Amount);

/// <summary>
/// Thanh toán (F16–F20; 4.3). <see cref="PaymentAttemptId"/> sinh khi mở màn thanh toán, giữ nguyên khi gửi lại.
/// <see cref="ExpectedAmountDue"/> là số phải trả app đang hiện; máy chủ tính lại, khác thì từ chối.
/// </summary>
/// <see cref="DebtCustomerId"/> có khi người bán bật Ghi nợ phần còn thiếu (F41, M06).
public sealed record CheckoutCommand(
    OrderInput Order,
    string PaymentAttemptId,
    long ExpectedAmountDue,
    IReadOnlyList<PaymentInput> Payments,
    long? DebtCustomerId);

/// <summary>Kết quả thanh toán: hoá đơn đã ghi; <see cref="IsReplay"/> khi đây là lần gửi lại của lần đã ghi (4.3 bước 2).</summary>
public sealed record CheckoutResult(long OrderId, bool IsReplay);

/// <summary>
/// Phần riêng của đơn bán khi mất mạng (mục 4.10, 9.3): máy đã bán, giờ bán đã chỉnh theo độ lệch với máy chủ, giờ máy chủ của
/// lần kết nối gần nhất trước lúc bán, mã tạm.
/// </summary>
public sealed record OfflineSale(long DeviceId, DateTimeOffset SoldAt, DateTimeOffset LastConnectedAt, string TemporaryCode);
