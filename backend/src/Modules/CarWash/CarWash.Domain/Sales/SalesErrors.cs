using AppManagers.Shared.Common;

namespace CarWash.Domain.Sales;

/// <summary>Mã lỗi khi tính tiền và thanh toán đơn (.claude/glossary.md), câu báo theo M04–M06.</summary>
public static class SalesErrors
{
    public const string InvalidQuantityCode = "INVALID_QUANTITY";
    public const string FractionalQuantityNotAllowedCode = "FRACTIONAL_QUANTITY_NOT_ALLOWED";
    public const string InvalidLineDiscountCode = "INVALID_LINE_DISCOUNT";
    public const string InvalidUnitPriceCode = "INVALID_UNIT_PRICE";
    public const string OrderDiscountTooLargeCode = "ORDER_DISCOUNT_TOO_LARGE";
    public const string InvalidOrderDiscountCode = "INVALID_ORDER_DISCOUNT";
    public const string InvalidPaymentCode = "INVALID_PAYMENT";
    public const string PaymentShortCode = "PAYMENT_SHORT";

    /// <summary>Tên trường kèm lỗi <see cref="PaymentShortCode"/>: số tiền còn thiếu.</summary>
    public const string ShortfallDetail = "shortfall";

    public static BusinessRuleException InvalidQuantity() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidQuantityCode,
            $"Số lượng phải lớn hơn 0, tối đa {OrderPricing.MaxQuantity:0.###} và tối đa 3 chữ số sau dấu phẩy.");

    public static BusinessRuleException FractionalQuantityNotAllowed(string productName) =>
        new(BusinessRuleKind.Invalid, FractionalQuantityNotAllowedCode, $"\"{productName}\" chỉ bán số lượng nguyên.");

    public static BusinessRuleException InvalidLineDiscount() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidLineDiscountCode,
            "Giá mới không được cao hơn đơn giá. Cần thu thêm, hãy chọn Công việc phát sinh.");

    public static BusinessRuleException InvalidUnitPrice() =>
        new(BusinessRuleKind.Invalid, InvalidUnitPriceCode, "Nhập đơn giá lớn hơn 0.");

    public static BusinessRuleException OrderDiscountTooLarge() =>
        new(BusinessRuleKind.Invalid, OrderDiscountTooLargeCode, "Giảm giá cả đơn không được vượt tổng thành tiền.");

    public static BusinessRuleException InvalidOrderDiscount() =>
        new(BusinessRuleKind.Invalid, InvalidOrderDiscountCode, "Giảm giá cả đơn: số đồng từ 0, hoặc 0–100% tối đa 2 số lẻ.");

    public static BusinessRuleException InvalidPayment(string reason) =>
        new(BusinessRuleKind.Invalid, InvalidPaymentCode, reason);

    public static BusinessRuleException PaymentShort(long shortfall) =>
        new(
            BusinessRuleKind.Invalid,
            PaymentShortCode,
            "Khách trả chưa đủ. Thu đủ trước khi hoàn tất.",
            new Dictionary<string, object?> { [ShortfallDetail] = shortfall });
}
