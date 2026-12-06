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
    public const string DebtNotAllowedCode = "DEBT_NOT_ALLOWED";
    public const string DebtorInactiveCode = "DEBTOR_INACTIVE";
    public const string OrderEmptyCode = "ORDER_EMPTY";
    public const string InvalidCancelReasonCode = "INVALID_CANCEL_REASON";
    public const string OrderNotFoundCode = "ORDER_NOT_FOUND";
    public const string OrderNotDraftCode = "ORDER_NOT_DRAFT";
    public const string OrderVersionConflictCode = "ORDER_VERSION_CONFLICT";
    public const string PriceChangedCode = "PRICE_CHANGED";
    public const string InvalidClientOrderIdCode = "INVALID_CLIENT_ORDER_ID";
    public const string AlreadyPaidCode = "ALREADY_PAID";
    public const string OrderCancelledCode = "ORDER_CANCELLED";
    public const string AmountMismatchCode = "AMOUNT_MISMATCH";
    public const string InvalidPaymentAttemptIdCode = "INVALID_PAYMENT_ATTEMPT_ID";
    public const string PaymentAttemptReusedCode = "PAYMENT_ATTEMPT_REUSED";
    public const string PaymentMethodUnavailableCode = "PAYMENT_METHOD_UNAVAILABLE";
    public const string NoReceivingAccountCode = "NO_RECEIVING_ACCOUNT";
    public const string OrderAlreadyCancelledCode = "ORDER_ALREADY_CANCELLED";
    public const string OrderNotCompletedCode = "ORDER_NOT_COMPLETED";

    /// <summary>
    /// Dữ liệu kèm lỗi <see cref="AlreadyPaidCode"/>: hoá đơn để mở và giờ thu, cho câu "lúc 13:46" (4.3 bước 3).
    /// Lỗi <see cref="OrderVersionConflictCode"/> cũng kèm id đơn để tải lại.
    /// </summary>
    public const string OrderIdDetail = "orderId";
    public const string CompletedAtDetail = "completedAt";

    /// <summary>Dữ liệu kèm lỗi <see cref="AmountMismatchCode"/>: số máy chủ tính.</summary>
    public const string AmountDueDetail = "amountDue";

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
            "Khách trả chưa đủ. Thu đủ hoặc ghi nợ phần còn thiếu.",
            new Dictionary<string, object?> { [ShortfallDetail] = shortfall });

    public static BusinessRuleException DebtNotAllowed() =>
        new(
            BusinessRuleKind.Forbidden,
            DebtNotAllowedCode,
            "Khách này chưa được phép nợ. Thu đủ tiền hoặc nhờ chủ tiệm.");

    public static BusinessRuleException DebtorInactive() =>
        new(BusinessRuleKind.Conflict, DebtorInactiveCode, "Khách này đã ngừng dùng, không ghi nợ được.");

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

    /// <summary>
    /// Đơn đã có trên máy chủ: kèm id để app tải lại được, kể cả khi lần lưu đầu đã ghi mà app không nhận được phản hồi
    /// (4.3 trường hợp 5, N32).
    /// </summary>
    public static BusinessRuleException OrderVersionConflict(long orderId) =>
        new(
            BusinessRuleKind.Conflict,
            OrderVersionConflictCode,
            "Đơn đã thay đổi trên máy khác. Tải lại đơn.",
            new Dictionary<string, object?> { [OrderIdDetail] = orderId });

    public static BusinessRuleException PriceChanged(long productId) =>
        new(
            BusinessRuleKind.Conflict,
            PriceChangedCode,
            "Giá sản phẩm vừa đổi. Tải lại danh sách sản phẩm rồi kiểm tra đơn.",
            new Dictionary<string, object?> { [ProductIdDetail] = productId });

    public static BusinessRuleException InvalidClientOrderId() =>
        new(BusinessRuleKind.Invalid, InvalidClientOrderIdCode, "Mã chống trùng của đơn phải là UUID.");

    public static BusinessRuleException AlreadyPaid(long orderId, DateTimeOffset completedAt) =>
        new(
            BusinessRuleKind.Conflict,
            AlreadyPaidCode,
            "Đơn đã được thu tiền trên máy khác. Đừng thu thêm tiền.",
            new Dictionary<string, object?> { [OrderIdDetail] = orderId, [CompletedAtDetail] = completedAt });

    public static BusinessRuleException OrderCancelled() =>
        new(BusinessRuleKind.Conflict, OrderCancelledCode, "Đơn đã bị huỷ, không thu tiền được.");

    public static BusinessRuleException AmountMismatch(long amountDue) =>
        new(
            BusinessRuleKind.Conflict,
            AmountMismatchCode,
            "Số phải trả đã thay đổi. Tải lại đơn rồi kiểm tra trước khi thu tiền.",
            new Dictionary<string, object?> { [AmountDueDetail] = amountDue });

    public static BusinessRuleException InvalidPaymentAttemptId() =>
        new(BusinessRuleKind.Invalid, InvalidPaymentAttemptIdCode, "Mã lần thanh toán phải là UUID.");

    public static BusinessRuleException PaymentAttemptReused() =>
        new(BusinessRuleKind.Conflict, PaymentAttemptReusedCode, "Mã lần thanh toán đã dùng cho đơn khác. Mở lại màn thanh toán.");

    public static BusinessRuleException PaymentMethodUnavailable() =>
        new(BusinessRuleKind.Conflict, PaymentMethodUnavailableCode, "Hình thức hoặc tài khoản vừa ngừng dùng. Chọn lại hình thức thanh toán.");

    public static BusinessRuleException NoReceivingAccount() =>
        new(BusinessRuleKind.Invalid, NoReceivingAccountCode, "Chưa có tài khoản nhận tiền. Chọn tài khoản hoặc nhờ chủ tiệm thêm.");

    public static BusinessRuleException OrderAlreadyCancelled() =>
        new(BusinessRuleKind.Conflict, OrderAlreadyCancelledCode, "Đơn đã được huỷ trước đó.");

    public static BusinessRuleException OrderNotCompleted() =>
        new(BusinessRuleKind.Conflict, OrderNotCompletedCode, "Đơn chưa thu tiền. Dùng Huỷ đơn lưu tạm.");
}
