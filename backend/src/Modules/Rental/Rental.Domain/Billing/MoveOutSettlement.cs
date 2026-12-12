namespace Rental.Domain.Billing;

/// <summary>Quyết toán cọc khi trả phòng (17.5 quy tắc 17, 18): cọc trừ vào nợ trước, thừa thì trả khách, thiếu thì khách còn nợ.</summary>
/// <param name="Deducted">Phần cọc trừ vào các hoá đơn còn nợ.</param>
/// <param name="Refund">Trả lại khách bằng phiếu chi Trả cọc.</param>
/// <param name="RemainingDebt">Khách còn nợ sau khi trừ hết cọc.</param>
public sealed record MoveOutSettlement(long Deducted, long Refund, long RemainingDebt)
{
    public static MoveOutSettlement Of(long depositHeld, long totalDebt)
    {
        var deducted = Math.Min(depositHeld, totalDebt);
        return new MoveOutSettlement(deducted, depositHeld - deducted, totalDebt - deducted);
    }
}
