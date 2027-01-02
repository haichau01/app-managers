using AppManagers.Shared.Common;

namespace Rental.Domain.Billing;

/// <summary>Lỗi của chốt chỉ số, hoá đơn phòng (docs/design/glossary.md, "Mã lỗi nghiệp vụ").</summary>
public static class BillingErrors
{
    public const string InvalidPeriodCode = "INVALID_BILLING_PERIOD";
    public const string MeterReadingDecreasedCode = "METER_READING_DECREASED";
    public const string MeterReadingLockedCode = "METER_READING_LOCKED";
    public const string LeaseAlreadyBilledCode = "LEASE_ALREADY_BILLED";
    public const string BillChangedCode = "BILL_CHANGED";
    public const string BillNotFoundCode = "BILL_NOT_FOUND";
    public const string AlreadyCancelledCode = "BILL_ALREADY_CANCELLED";
    public const string InvalidAdjustmentCode = "INVALID_BILL_ADJUSTMENT";
    public const string NegativeTotalCode = "NEGATIVE_BILL_TOTAL";
    public const string BillHasPaymentsCode = "BILL_HAS_PAYMENTS";
    public const string TotalBelowPaidCode = "BILL_TOTAL_BELOW_PAID";
    public const string DebtExceededCode = "DEBT_EXCEEDED";
    public const string FinalBillCode = "FINAL_BILL";
    public const string BillOfEndedLeaseCode = "BILL_OF_ENDED_LEASE";
    public const string MoveOutMonthBilledCode = "MOVE_OUT_MONTH_BILLED";
    public const string BillCodeMismatchCode = "BILL_CODE_MISMATCH";
    public const string BillSharesReceiptCode = "BILL_SHARES_RECEIPT";
    public const string BillTrashExpiredCode = "BILL_TRASH_EXPIRED";
    public const string BillPeriodTakenCode = "BILL_PERIOD_TAKEN";
    public const string LeaseChangedSinceDeletionCode = "LEASE_CHANGED_SINCE_DELETION";
    public const string DeletedBillOfEndedLeaseCode = "DELETED_BILL_OF_ENDED_LEASE";

    public static BusinessRuleException InvalidPeriod() =>
        new(BusinessRuleKind.Invalid, InvalidPeriodCode, "Chọn tháng làm hoá đơn, không chọn tháng ở tương lai.");

    /// <param name="meterName">"điện" hoặc "nước".</param>
    public static BusinessRuleException MeterReadingDecreased(string roomCode, string meterName) =>
        new(
            BusinessRuleKind.Invalid,
            MeterReadingDecreasedCode,
            $"Phòng {roomCode}: số {meterName} mới nhỏ hơn số cũ. Sửa lại số, hoặc ghi thay đồng hồ.");

    public static BusinessRuleException MeterReadingLocked(string roomCode) =>
        new(
            BusinessRuleKind.Conflict,
            MeterReadingLockedCode,
            $"Phòng {roomCode} đã có hoá đơn kỳ này hoặc kỳ sau, không đổi chỉ số được. Muốn sửa thì huỷ hoá đơn trước.");

    public static BusinessRuleException BillChanged() =>
        new(BusinessRuleKind.Conflict, BillChangedCode, "Hoá đơn vừa được sửa ở máy khác. Đóng bảng này, xem lại hoá đơn rồi sửa lại.");

    public static BusinessRuleException LeaseAlreadyBilled() =>
        new(
            BusinessRuleKind.Conflict,
            LeaseAlreadyBilledCode,
            "Hợp đồng đã có hoá đơn, không đổi được ngày vào và chỉ số lúc vào. Muốn sửa thì huỷ hoá đơn trước.");

    /// <summary>Hoá đơn không có, hoặc của khu khác: cùng một câu (mục 17.2).</summary>
    public static BusinessRuleException BillNotFound() =>
        new(BusinessRuleKind.NotFound, BillNotFoundCode, "Không có hoá đơn này.");

    public static BusinessRuleException AlreadyCancelled() =>
        new(BusinessRuleKind.Conflict, AlreadyCancelledCode, "Hoá đơn này đã được huỷ.");

    public static BusinessRuleException InvalidAdjustment() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidAdjustmentCode,
            $"Mỗi khoản cộng, trừ cần nội dung tối đa {BillLine.MaxDescriptionLength} ký tự và số tiền từ 1 đến 999.999.999đ; tối đa {Bill.MaxAdjustmentCount} khoản.");

    public static BusinessRuleException NegativeTotal() =>
        new(BusinessRuleKind.Invalid, NegativeTotalCode, "Khoản trừ lớn hơn tổng các khoản khác. Tổng hoá đơn không được âm.");

    /// <summary>17.5 quy tắc 15.</summary>
    public static BusinessRuleException BillHasPayments() =>
        new(BusinessRuleKind.Conflict, BillHasPaymentsCode, "Hoá đơn đã thu tiền hoặc đã trừ cọc. Huỷ phiếu thu ở Sổ quỹ, hoặc huỷ trả phòng, rồi mới huỷ hoá đơn.");

    /// <summary>Phần đã thu không được vượt tổng hoá đơn (mục 17.9, phan_bo_thu).</summary>
    public static BusinessRuleException TotalBelowPaid() =>
        new(BusinessRuleKind.Conflict, TotalBelowPaidCode, "Tổng hoá đơn không được thấp hơn số đã thu và đã trừ cọc. Huỷ phiếu thu ở Sổ quỹ, hoặc huỷ trả phòng trước.");

    /// <summary>Huỷ riêng thì hợp đồng đã kết thúc không làm lại hoá đơn được (17.5 quy tắc 22).</summary>
    public static BusinessRuleException FinalBill() =>
        new(BusinessRuleKind.Conflict, FinalBillCode, "Đây là hoá đơn cuối lúc trả phòng. Mở phòng và chọn Huỷ trả phòng để huỷ cùng lúc.");

    /// <summary>Huỷ xong thì mất khoản nợ mà không tạo lại hoá đơn được (17.5 quy tắc 15).</summary>
    public static BusinessRuleException BillOfEndedLease() =>
        new(BusinessRuleKind.Conflict, BillOfEndedLeaseCode, "Khách đã trả phòng nên không huỷ hoá đơn được. Muốn huỷ thì mở phòng và chọn Huỷ trả phòng trước.");

    public static BusinessRuleException BillCodeMismatch() =>
        new(BusinessRuleKind.Invalid, BillCodeMismatchCode, "Mã hoá đơn gõ lại chưa đúng.");

    /// <summary>Bỏ cả phiếu thì mất tiền của hoá đơn khác (PF26).</summary>
    public static BusinessRuleException BillSharesReceipt(string receiptCode) =>
        new(
            BusinessRuleKind.Conflict,
            BillSharesReceiptCode,
            $"Phiếu thu {receiptCode} trả chung cho hoá đơn khác nên chưa xoá được. Huỷ phiếu đó ở Sổ quỹ trước.",
            new Dictionary<string, object?> { ["receiptCode"] = receiptCode });

    public static BusinessRuleException TrashExpired() =>
        new(BusinessRuleKind.Conflict, BillTrashExpiredCode, "Hoá đơn đã xoá quá 30 ngày, không khôi phục được nữa.");

    public static BusinessRuleException BillPeriodTaken() =>
        new(BusinessRuleKind.Conflict, BillPeriodTakenCode, "Phòng đã có hoá đơn khác của tháng này. Xoá hoặc huỷ hoá đơn đó rồi khôi phục lại.");

    /// <summary>Hoá đơn giữ số lúc tạo; chỉ số, hợp đồng đã sửa thì hoá đơn cũ không còn khớp với kỳ sau.</summary>
    public static BusinessRuleException LeaseChangedSinceDeletion() =>
        new(
            BusinessRuleKind.Conflict,
            LeaseChangedSinceDeletionCode,
            "Hợp đồng hoặc chỉ số đã sửa sau khi xoá, hoá đơn cũ không còn đúng. Vào Chốt chỉ số để tạo hoá đơn mới.");

    /// <summary>Tiền cọc đã quyết toán theo các hoá đơn lúc trả phòng (PF26).</summary>
    public static BusinessRuleException DeletedBillOfEndedLease() =>
        new(
            BusinessRuleKind.Conflict,
            DeletedBillOfEndedLeaseCode,
            "Khách đã trả phòng nên không xoá, không khôi phục hoá đơn được. Mở phòng và chọn Huỷ trả phòng trước.");

    /// <summary>Hoá đơn cuối là của tháng trả phòng, nên không được có hoá đơn của tháng sau đó (17.5 quy tắc 17a).</summary>
    public static BusinessRuleException MoveOutMonthBilled(DateOnly month) =>
        new(
            BusinessRuleKind.Conflict,
            MoveOutMonthBilledCode,
            $"Phòng đã có hoá đơn tháng {month:MM/yyyy}, sau ngày trả. Huỷ hoá đơn đó trước, hoặc chọn ngày trả khác.");

    /// <summary>17.5 quy tắc 14; cùng mã với thu nợ của rửa xe.</summary>
    public static BusinessRuleException DebtExceeded(long remainingDebt) =>
        new(
            BusinessRuleKind.Conflict,
            DebtExceededCode,
            "Số tiền thu lớn hơn số còn nợ. Tải lại để xem số nợ mới.",
            new Dictionary<string, object?> { ["remainingDebt"] = remainingDebt });
}
