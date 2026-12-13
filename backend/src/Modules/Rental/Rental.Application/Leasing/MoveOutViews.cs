using Rental.Application.Billing;

namespace Rental.Application.Leasing;

/// <param name="Water">Chỉ cần khi khu tính nước theo khối.</param>
/// <param name="Adjustments">Bồi thường và khoản cộng, trừ khác của hoá đơn cuối.</param>
public record MoveOutInput(
    DateOnly? MoveOutDate, MeterView? Electricity, MeterView? Water, IReadOnlyList<BillAdjustmentInput>? Adjustments);

/// <param name="RefundAmount">Tiền trả lại khách mà người dùng đang thấy; khác số máy chủ tính thì từ chối để xem lại.</param>
/// <param name="RemainingDebt">Khách còn nợ mà người dùng đang thấy; kiểm tra như <paramref name="RefundAmount"/>.</param>
/// <param name="RefundFundId">Quỹ chi trả cọc; bỏ trống được khi không trả lại đồng nào.</param>
public sealed record NewMoveOutInput(
    string? IdempotencyKey,
    long? RefundAmount,
    long? RemainingDebt,
    long? RefundFundId,
    DateOnly? MoveOutDate,
    MeterView? Electricity,
    MeterView? Water,
    IReadOnlyList<BillAdjustmentInput>? Adjustments)
    : MoveOutInput(MoveOutDate, Electricity, Water, Adjustments);

/// <summary>Quyết toán thử, chưa ghi gì (PM11).</summary>
/// <param name="Lines">Các khoản của hoá đơn cuối.</param>
/// <param name="PreviousDebt">Nợ cũ của hợp đồng, chưa gồm hoá đơn cuối.</param>
/// <param name="DepositHeld">Cọc đang giữ.</param>
/// <param name="DepositDeducted">Phần cọc trừ vào hoá đơn cuối và nợ cũ.</param>
public sealed record MoveOutPreview(
    IReadOnlyList<BillLineView> Lines,
    long BillTotal,
    long PreviousDebt,
    long DepositHeld,
    long DepositDeducted,
    long RefundAmount,
    long RemainingDebt);

/// <summary>Lần thuê đã kết thúc của phòng (PM03).</summary>
/// <param name="DepositHeld">Khác 0 khi phiếu chi Trả cọc đã bị huỷ.</param>
public sealed record PastLeaseView(
    long Id, string MainTenantName, DateOnly StartDate, DateOnly MoveOutDate, long FinalBillId, long DebtAmount, long DepositHeld);
