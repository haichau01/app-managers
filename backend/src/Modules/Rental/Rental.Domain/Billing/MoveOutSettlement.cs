namespace Rental.Domain.Billing;

/// <summary>
/// Quyết toán khi trả phòng (17.5 quy tắc 17, 17a, 18): cọc trừ vào nợ trước, thừa thì trả khách, thiếu thì khách còn nợ. Tháng trả phòng đã thu
/// nhiều hơn hoá đơn cuối thì trả lại phần dư.
/// </summary>
/// <param name="Deducted">Phần cọc trừ vào các hoá đơn còn nợ.</param>
/// <param name="DepositRefund">Trả lại khách bằng phiếu chi Trả cọc.</param>
/// <param name="RentRefund">Trả lại khách bằng phiếu chi Trả lại tiền phòng.</param>
/// <param name="RemainingDebt">Khách còn nợ sau khi trừ hết cọc.</param>
public sealed record MoveOutSettlement(long Deducted, long DepositRefund, long RentRefund, long RemainingDebt)
{
    /// <summary>Tổng tiền đưa lại khách.</summary>
    public long Refund => DepositRefund + RentRefund;

    /// <param name="previousDebt">Nợ các tháng trước tháng trả phòng.</param>
    /// <param name="billPaid">Đã thu của hoá đơn tháng được hoá đơn cuối thay thế.</param>
    public static MoveOutSettlement Of(long depositHeld, long previousDebt, long billTotal, long billPaid)
    {
        var totalDebt = previousDebt + Math.Max(0, billTotal - billPaid);
        var deducted = Math.Min(depositHeld, totalDebt);
        return new MoveOutSettlement(deducted, depositHeld - deducted, Math.Max(0, billPaid - billTotal), totalDebt - deducted);
    }
}
