using AppManagers.Shared.Common;

namespace CarWash.Domain.Sales;

/// <summary>Mã lỗi khi đồng bộ đơn ngoại tuyến và xử lý đơn vướng (mục 4.10, M25).</summary>
public static class PendingOrderErrors
{
    public const string NotFoundCode = "PENDING_ORDER_NOT_FOUND";
    public const string AlreadyResolvedCode = "PENDING_ORDER_ALREADY_RESOLVED";
    public const string InvalidDiscardReasonCode = "INVALID_DISCARD_REASON";
    public const string OfflineDebtNotAllowedCode = "OFFLINE_DEBT_NOT_ALLOWED";
    public const string InvalidTemporaryCodeCode = "INVALID_TEMPORARY_CODE";
    public const string NotSellerCode = "NOT_SELLER";
    public const string SoldInFutureCode = "SOLD_AT_IN_FUTURE";

    public static BusinessRuleException NotFound() =>
        new(BusinessRuleKind.NotFound, NotFoundCode, "Không tìm thấy đơn chờ xử lý.");

    public static BusinessRuleException AlreadyResolved() =>
        new(BusinessRuleKind.Conflict, AlreadyResolvedCode, "Đơn này đã được xử lý trước đó.");

    public static BusinessRuleException InvalidDiscardReason() =>
        new(BusinessRuleKind.Invalid, InvalidDiscardReasonCode, $"Lý do bỏ đơn từ {PendingOrder.MinNoteLength} đến {PendingOrder.MaxNoteLength} ký tự.");

    public static BusinessRuleException OfflineDebtNotAllowed() =>
        new(BusinessRuleKind.Invalid, OfflineDebtNotAllowedCode, "Khi mất mạng không ghi nợ được (mục 4.10).");

    public static BusinessRuleException InvalidTemporaryCode() =>
        new(BusinessRuleKind.Invalid, InvalidTemporaryCodeCode, "Mã tạm không đúng dạng của máy này.");

    /// <summary>Ghi đơn vướng với giờ bán sau giờ máy chủ (mục 4.10, quy tắc 6): chủ tiệm chọn lại giờ.</summary>
    public static BusinessRuleException SoldInFuture() =>
        new(BusinessRuleKind.Invalid, SoldInFutureCode, "Giờ bán ở sau giờ hiện tại. Chọn lại giờ bán.");

    /// <summary>Thu ngân chỉ gửi đơn mình bán; gửi hộ chỉ chủ tiệm (mục 4.10, quy tắc 10).</summary>
    public static BusinessRuleException NotSeller() =>
        new(BusinessRuleKind.Forbidden, NotSellerCode, "Chỉ chủ tiệm gửi hộ được đơn của người khác.");
}
