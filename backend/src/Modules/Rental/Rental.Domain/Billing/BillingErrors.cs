using AppManagers.Shared.Common;

namespace Rental.Domain.Billing;

/// <summary>Lỗi của chốt chỉ số, hoá đơn phòng (.claude/glossary.md, "Mã lỗi nghiệp vụ").</summary>
public static class BillingErrors
{
    public const string InvalidPeriodCode = "INVALID_BILLING_PERIOD";
    public const string MeterReadingDecreasedCode = "METER_READING_DECREASED";
    public const string MeterReadingLockedCode = "METER_READING_LOCKED";
    public const string LeaseAlreadyBilledCode = "LEASE_ALREADY_BILLED";
    public const string BillNotFoundCode = "BILL_NOT_FOUND";
    public const string AlreadyCancelledCode = "BILL_ALREADY_CANCELLED";
    public const string InvalidAdjustmentCode = "INVALID_BILL_ADJUSTMENT";
    public const string NegativeTotalCode = "NEGATIVE_BILL_TOTAL";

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
            $"Phòng {roomCode} đã có hoá đơn kỳ này hoặc đã chốt kỳ sau, không đổi chỉ số được. Muốn sửa thì huỷ hoá đơn trước.");

    public static BusinessRuleException LeaseAlreadyBilled() =>
        new(
            BusinessRuleKind.Conflict,
            LeaseAlreadyBilledCode,
            "Hợp đồng đã có hoá đơn, không đổi được ngày vào và chỉ số lúc vào. Muốn sửa thì huỷ hoá đơn trước.");

    /// <summary>Hoá đơn không có, hoặc của khu khác: cùng một câu (mục 17.2).</summary>
    public static BusinessRuleException BillNotFound() =>
        new(BusinessRuleKind.NotFound, BillNotFoundCode, "Không có hoá đơn này trong khu.");

    public static BusinessRuleException AlreadyCancelled() =>
        new(BusinessRuleKind.Conflict, AlreadyCancelledCode, "Hoá đơn này đã được huỷ.");

    public static BusinessRuleException InvalidAdjustment() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidAdjustmentCode,
            $"Mỗi khoản cộng, trừ cần nội dung tối đa {BillLine.MaxDescriptionLength} ký tự và số tiền từ 1 đến 999.999.999đ; tối đa {Bill.MaxAdjustmentCount} khoản.");

    public static BusinessRuleException NegativeTotal() =>
        new(BusinessRuleKind.Invalid, NegativeTotalCode, "Khoản trừ lớn hơn tổng các khoản khác. Tổng hoá đơn không được âm.");
}
