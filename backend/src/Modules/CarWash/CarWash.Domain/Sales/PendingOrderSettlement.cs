namespace CarWash.Domain.Sales;

/// <summary>
/// Đơn vướng có số tiền lệch khi ghi thành hoá đơn (mục 4.10, quy tắc 8; N24). So số thực giữ với số máy chủ tính:
/// thu dư thì hoá đơn ghi số máy chủ tính, phần dư thành phiếu thu khác; thu thiếu thì cộng phần thiếu vào giảm cả đơn.
/// </summary>
public static class PendingOrderSettlement
{
    /// <summary>
    /// Thu thiếu: giảm cả đơn theo VNĐ = số tiền giảm cả đơn đã tính (kể cả khi đang giảm theo %) + phần thiếu (T39).
    /// </summary>
    public static OrderDiscount DiscountWithShortfall(long currentOrderDiscountAmount, long shortfall) =>
        OrderDiscount.ByAmount(currentOrderDiscountAmount + shortfall);

    /// <summary>
    /// Thu dư: lấy phần dư khỏi các khoản đã giữ, khoản tiền mặt trước, thiếu thì lấy từ các khoản sau cùng.
    /// </summary>
    /// <param name="keptAmounts">Số thực giữ của từng khoản theo thứ tự trên đơn.</param>
    /// <returns>Phần dư lấy ra ở từng khoản, cùng thứ tự.</returns>
    public static IReadOnlyList<long> TakeExcess(IReadOnlyList<KeptAmount> keptAmounts, long excess)
    {
        var taken = new long[keptAmounts.Count];
        var remaining = excess;
        var order = Enumerable.Range(0, keptAmounts.Count)
            .Where(index => keptAmounts[index].IsCash)
            .Concat(Enumerable.Range(0, keptAmounts.Count).Reverse().Where(index => !keptAmounts[index].IsCash));
        foreach (var index in order)
        {
            if (remaining == 0)
            {
                break;
            }

            taken[index] = Math.Min(keptAmounts[index].Amount, remaining);
            remaining -= taken[index];
        }

        return taken;
    }
}

/// <summary>Số thực giữ của một khoản thanh toán; tiền mặt đã trừ tiền thối.</summary>
public sealed record KeptAmount(bool IsCash, long Amount);
