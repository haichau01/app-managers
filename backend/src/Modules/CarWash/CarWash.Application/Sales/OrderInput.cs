namespace CarWash.Application.Sales;

/// <summary>
/// Một dòng của đơn đang nhập như app gửi. <see cref="LineId"/> có khi dòng đã lưu trên máy chủ: dòng đó giữ đơn giá đã lưu
/// (6.1 quy tắc 11). Kiểu giảm là <see cref="LineDiscountTypes"/> hoặc trống; Api đã kiểm tra kiểu và trường đi kèm.
/// </summary>
/// <param name="UnitPrice">Đơn giá app đang hiện. Hàng hoá nhập giá khi bán: giá người bán nhập.</param>
public sealed record DraftLineInput(
    long? LineId,
    long ProductId,
    decimal Quantity,
    long UnitPrice,
    string? DiscountType,
    long? DiscountAmount,
    decimal? DiscountPercent,
    long? NewPrice,
    string? Note);

/// <summary>
/// Nội dung đơn app gửi khi Lưu tạm (F14) và khi thanh toán (4.3). <see cref="ClientOrderId"/> do app sinh khi bắt đầu đơn, giữ suốt đời đơn.
/// <see cref="ExpectedVersion"/> trống khi app chưa từng lưu đơn này.
/// </summary>
/// <param name="OrderDiscountType">Một giá trị của <c>DiscountTypes</c> hoặc trống.</param>
public sealed record OrderInput(
    string ClientOrderId,
    int? ExpectedVersion,
    string? LicensePlate,
    string? CustomerName,
    string? CustomerPhone,
    string? OrderDiscountType,
    long? OrderDiscountAmount,
    decimal? OrderDiscountPercent,
    IReadOnlyList<DraftLineInput> Lines);
