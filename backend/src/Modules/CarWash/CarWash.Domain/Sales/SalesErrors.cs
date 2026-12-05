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
    public const string OrderEmptyCode = "ORDER_EMPTY";
    public const string InvalidCancelReasonCode = "INVALID_CANCEL_REASON";
    public const string OrderNotFoundCode = "ORDER_NOT_FOUND";
    public const string OrderNotDraftCode = "ORDER_NOT_DRAFT";
    public const string OrderVersionConflictCode = "ORDER_VERSION_CONFLICT";
    public const string PriceChangedCode = "PRICE_CHANGED";
    public const string InvalidClientOrderIdCode = "INVALID_CLIENT_ORDER_ID";

    /// <summary>Dữ liệu kèm lỗi <see cref="OrderNotDraftCode"/>: trạng thái mới, để app báo đúng (4.3, N32).</summary>
    public const string StatusDetail = "status";

    /// <summary>Dữ liệu kèm lỗi <see cref="PriceChangedCode"/>: sản phẩm vừa đổi giá.</summary>
    public const string ProductIdDetail = "productId";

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

    public static BusinessRuleException OrderEmpty() =>
        new(BusinessRuleKind.Invalid, OrderEmptyCode, "Chưa chọn sản phẩm/dịch vụ.");

    public static BusinessRuleException InvalidCancelReason() =>
        new(BusinessRuleKind.Invalid, InvalidCancelReasonCode, "Lý do huỷ hoá đơn từ 3 đến 200 ký tự.");

    public static BusinessRuleException OrderNotFound() =>
        new(BusinessRuleKind.NotFound, OrderNotFoundCode, "Không có đơn này.");

    /// <param name="status">Trạng thái mới như API gửi, ví dụ COMPLETED.</param>
    public static BusinessRuleException OrderNotDraft(string status) =>
        new(
            BusinessRuleKind.Conflict,
            OrderNotDraftCode,
            "Đơn không còn lưu tạm: đã được thu tiền hoặc đã huỷ trên máy khác.",
            new Dictionary<string, object?> { [StatusDetail] = status });

    public static BusinessRuleException OrderVersionConflict() =>
        new(BusinessRuleKind.Conflict, OrderVersionConflictCode, "Đơn đã thay đổi trên máy khác. Tải lại đơn.");

    public static BusinessRuleException PriceChanged(long productId) =>
        new(
            BusinessRuleKind.Conflict,
            PriceChangedCode,
            "Giá sản phẩm vừa đổi. Tải lại danh sách sản phẩm rồi kiểm tra đơn.",
            new Dictionary<string, object?> { [ProductIdDetail] = productId });

    public static BusinessRuleException InvalidClientOrderId() =>
        new(BusinessRuleKind.Invalid, InvalidClientOrderIdCode, "Mã chống trùng của đơn phải là UUID.");
}
