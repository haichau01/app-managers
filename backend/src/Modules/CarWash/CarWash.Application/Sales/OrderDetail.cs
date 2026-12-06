namespace CarWash.Application.Sales;

/// <summary>
/// Một đơn đủ để mở lại ở M04 và xem ở M09 (F23), cho cả hai vai trò. Mã chống trùng để app lưu tạm, thanh toán tiếp đơn đã mở. Không có giá vốn (mục 6 thiết kế source base).
/// Trạng thái là <see cref="OrderStatuses"/>; kiểu giảm cả đơn là <c>DiscountTypes</c>.
/// <see cref="DebtAmount"/> là phần ghi nợ lúc hoàn tất (9.3, ghi_no), cho khách <see cref="CustomerId"/>.
/// <see cref="DebtCollections"/> là tiền thu nợ còn hiệu lực đã trừ vào hoá đơn, để M09 báo đủ số hoàn khi huỷ (4.4, 6.5 quy tắc 5).
/// <see cref="RemainingDebt"/> là số còn nợ của hoá đơn (6.5 quy tắc 1), 0 với đơn chưa hoàn tất hay đã huỷ, để M07, M09 báo "Còn nợ".
/// </summary>
public sealed record OrderDetail(
    long Id,
    string OrderCode,
    string? InvoiceCode,
    string ClientOrderId,
    string Status,
    int Version,
    string? LicensePlate,
    string? CustomerName,
    string? CustomerPhone,
    long TotalListAmount,
    long TotalLineAmount,
    string? OrderDiscountType,
    decimal? OrderDiscountPercent,
    long OrderDiscountAmount,
    long AmountDue,
    long CashReceived,
    long ChangeAmount,
    long? CustomerId,
    long DebtAmount,
    DateTimeOffset CreatedAt,
    string CreatedByName,
    DateTimeOffset? CompletedAt,
    long? CollectedById,
    string? CollectedByName,
    DateTimeOffset? CancelledAt,
    string? CancelledByName,
    string? CancelReason,
    long? RecreatedFromOrderId,
    IReadOnlyList<OrderLineDetail> Lines,
    IReadOnlyList<PaymentDetail> Payments,
    IReadOnlyList<DebtCollectionDetail> DebtCollections,
    long RemainingDebt);

/// <summary>
/// Một dòng đơn. Kiểu giảm là <see cref="LineDiscountTypes"/>. Hai công tắc của sản phẩm (đọc lúc xem) để M05 sửa đúng cách:
/// sản phẩm nhập giá khi bán thì sửa được đơn giá, tắt số lượng lẻ thì chỉ nhận số nguyên.
/// </summary>
public sealed record OrderLineDetail(
    long Id,
    long ProductId,
    string ProductCode,
    string ProductName,
    string? Unit,
    string CategoryName,
    decimal Quantity,
    long UnitPrice,
    string? DiscountType,
    long? DiscountAmount,
    decimal? DiscountPercent,
    long DiscountedPrice,
    long ListAmount,
    long LineAmount,
    long AllocatedOrderDiscount,
    long NetRevenue,
    string? Note,
    bool AllowsFractionalQuantity,
    bool RequiresPriceAtSale);

/// <summary>Một khoản thanh toán: tên hình thức lúc bán, quỹ nhận tiền, số thực giữ.</summary>
public sealed record PaymentDetail(long Id, string PaymentMethodName, long FundId, string FundName, long Amount);

/// <summary>Một lần thu nợ còn hiệu lực đã trừ vào hoá đơn: quỹ đã nhận và số tiền trừ vào hoá đơn này.</summary>
public sealed record DebtCollectionDetail(long FundId, string FundName, long Amount);
