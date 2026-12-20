using AppManagers.Shared.Common;

namespace CarWash.Domain.Receivables;

/// <summary>Mã lỗi thu nợ (docs/design/glossary.md), câu báo theo M22.</summary>
public static class DebtErrors
{
    public const string InvalidAmountCode = "INVALID_DEBT_COLLECTION_AMOUNT";
    public const string DebtExceededCode = "DEBT_EXCEEDED";
    public const string ReceiptNotFoundCode = "DEBT_RECEIPT_NOT_FOUND";
    public const string ReceiptAlreadyCancelledCode = "DEBT_RECEIPT_ALREADY_CANCELLED";
    public const string ReceiptOnCancelledInvoiceCode = "DEBT_RECEIPT_ON_CANCELLED_INVOICE";

    /// <summary>Tên trường kèm lỗi <see cref="DebtExceededCode"/>: số còn nợ hiện tại, để app tải lại.</summary>
    public const string RemainingDebtDetail = "remainingDebt";

    public static BusinessRuleException InvalidAmount() =>
        new(BusinessRuleKind.Invalid, InvalidAmountCode, "Số tiền thu nợ phải là số nguyên lớn hơn 0.");

    public static BusinessRuleException DebtExceeded(long remainingDebt) =>
        new(
            BusinessRuleKind.Conflict,
            DebtExceededCode,
            remainingDebt == 0 ? "Không còn nợ để thu. Số nợ đã thay đổi." : "Số tiền vượt số còn nợ. Số nợ đã thay đổi hoặc nhập nhầm.",
            new Dictionary<string, object?> { [RemainingDebtDetail] = remainingDebt });

    public static BusinessRuleException ReceiptNotFound() =>
        new(BusinessRuleKind.NotFound, ReceiptNotFoundCode, "Không có phiếu thu nợ này.");

    public static BusinessRuleException ReceiptAlreadyCancelled() =>
        new(BusinessRuleKind.Conflict, ReceiptAlreadyCancelledCode, "Phiếu thu nợ này đã được huỷ.");

    public static BusinessRuleException ReceiptOnCancelledInvoice() =>
        new(
            BusinessRuleKind.Conflict,
            ReceiptOnCancelledInvoiceCode,
            "Phiếu đã trừ vào hoá đơn đã huỷ, tiền đã hoàn khi huỷ hoá đơn. Không huỷ phiếu này được.");
}
