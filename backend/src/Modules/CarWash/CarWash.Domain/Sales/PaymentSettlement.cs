namespace CarWash.Domain.Sales;

/// <summary>Kết quả thanh toán của đơn (mục 6.1 quy tắc 13–15).</summary>
/// <param name="CashKept">Tiền mặt ghi vào quỹ = tiền khách đưa − tiền thối.</param>
/// <param name="Shortfall">Phần khách trả thiếu; lớn hơn 0 thì phải ghi nợ mới hoàn tất được (quy tắc 14).</param>
public sealed record PaymentSettlementResult(long CashReceived, long ChangeAmount, long CashKept, long NonCashTotal, long Shortfall);

/// <summary>
/// Thanh toán kết hợp theo mục 6.1 quy tắc 13–15 (F18, F19). Hàm thuần, test bằng ví dụ dùng chung với React.
/// Trả thiếu không phải lỗi ở đây: đơn quyết định ghi nợ hay từ chối.
/// </summary>
public static class PaymentSettlement
{
    /// <param name="cashReceived">Tiền mặt khách đưa; không có khoản tiền mặt thì null.</param>
    /// <param name="nonCashAmounts">Số tiền từng khoản không phải tiền mặt.</param>
    public static PaymentSettlementResult Settle(long amountDue, long? cashReceived, IReadOnlyList<long> nonCashAmounts)
    {
        if (cashReceived is <= 0 || nonCashAmounts.Any(amount => amount <= 0))
        {
            throw SalesErrors.InvalidPayment("Mỗi khoản thanh toán phải lớn hơn 0.");
        }

        // Quy tắc 15: đơn 0đ không có khoản thanh toán
        if (amountDue == 0 && (cashReceived is not null || nonCashAmounts.Count > 0))
        {
            throw SalesErrors.InvalidPayment("Đơn 0đ không có khoản thanh toán.");
        }

        // Quy tắc 13: khoản không phải tiền mặt không vượt số phải trả; đã đủ thì không nhập thêm tiền mặt
        var nonCashTotal = nonCashAmounts.Sum();
        if (nonCashTotal > amountDue)
        {
            throw SalesErrors.InvalidPayment("Chuyển khoản và các khoản khác không được vượt số phải trả.");
        }

        if (nonCashTotal == amountDue && cashReceived is not null)
        {
            throw SalesErrors.InvalidPayment("Các khoản khác đã đủ, không nhập thêm tiền mặt.");
        }

        // Quy tắc 14: thừa thì thối; thiếu thì tiền thối bằng 0, phần thiếu phải ghi nợ
        var cash = cashReceived ?? 0;
        var paid = cash + nonCashTotal;
        var change = Math.Max(paid - amountDue, 0);
        var shortfall = Math.Max(amountDue - paid, 0);
        return new PaymentSettlementResult(cash, change, cash - change, nonCashTotal, shortfall);
    }
}
