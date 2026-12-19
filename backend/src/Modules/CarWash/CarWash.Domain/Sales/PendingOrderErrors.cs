using AppManagers.Shared.Common;

namespace CarWash.Domain.Sales;

/// <summary>Mã lỗi khi đồng bộ đơn ngoại tuyến và xử lý đơn vướng (mục 4.10, M25).</summary>
public static class PendingOrderErrors
{
    public const string NotFoundCode = "PENDING_ORDER_NOT_FOUND";
    public const string AlreadyResolvedCode = "PENDING_ORDER_ALREADY_RESOLVED";
    public const string AlreadyPendingCode = "ORDER_ALREADY_PENDING";
    public const string PendingOrderDiscardedCode = "PENDING_ORDER_DISCARDED";
    public const string InvalidDiscardReasonCode = "INVALID_DISCARD_REASON";
    public const string OfflineDebtNotAllowedCode = "OFFLINE_DEBT_NOT_ALLOWED";
    public const string InvalidTemporaryCodeCode = "INVALID_TEMPORARY_CODE";
    public const string NotSellerCode = "NOT_SELLER";
    public const string SoldInFutureCode = "SOLD_AT_IN_FUTURE";
    public const string SoldBeforeFundStartCode = "SOLD_BEFORE_FUND_START";

    /// <summary>Thanh toán lại một lần thu đã vào Đơn chờ xử lý và chưa thành hoá đơn (mục 4.3, bước 1).</summary>
    public static BusinessRuleException AlreadySentAsPending(PendingOrder pending) =>
        pending.Status == PendingOrderStatus.Discarded
            ? new(BusinessRuleKind.Conflict, PendingOrderDiscardedCode, $"Chủ tiệm đã bỏ đơn này. Lý do: {pending.Note}")
            : new(BusinessRuleKind.Conflict, AlreadyPendingCode, "Đơn này đã gửi lên và đang chờ chủ tiệm xử lý. Đừng thu thêm tiền.");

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

    /// <summary>Giờ bán trước ngày bắt đầu của quỹ nhận tiền (mục 4.10, quy tắc 5); câu này cũng là lý do vướng ở M25.</summary>
    public static BusinessRuleException SoldBeforeFundStart(string fundName, DateOnly fundStartDate) =>
        new(BusinessRuleKind.Invalid, SoldBeforeFundStartCode, $"Giờ bán trước ngày bắt đầu của quỹ {fundName} ({fundStartDate:dd/MM/yyyy})");

    /// <summary>Thu ngân chỉ gửi đơn mình bán; gửi hộ chỉ chủ tiệm (mục 4.10, quy tắc 10).</summary>
    public static BusinessRuleException NotSeller() =>
        new(BusinessRuleKind.Forbidden, NotSellerCode, "Chỉ chủ tiệm gửi hộ được đơn của người khác.");
}
