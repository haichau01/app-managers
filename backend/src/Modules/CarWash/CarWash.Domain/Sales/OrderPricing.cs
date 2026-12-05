using AppManagers.Shared.Common;

namespace CarWash.Domain.Sales;

/// <summary>Một dòng cần tính: số lượng, đơn giá, giảm giá dòng (mục 6.1 quy tắc 1–3).</summary>
public sealed record LinePriceInput(decimal Quantity, long UnitPrice, LineDiscount? Discount);

/// <summary>Kết quả một dòng, theo đúng thứ tự dòng gửi vào.</summary>
public sealed record LinePrice(
    long DiscountedPrice,
    long ListAmount,
    long LineAmount,
    long AllocatedOrderDiscount,
    long NetRevenue);

/// <summary>Kết quả cả đơn (mục 6.1 quy tắc 1–7).</summary>
public sealed record OrderPrice(
    IReadOnlyList<LinePrice> Lines,
    long TotalListAmount,
    long TotalLineAmount,
    long OrderDiscountAmount,
    long AmountDue);

/// <summary>
/// Tính tiền đơn theo mục 6.1 quy tắc 1–7. Hàm thuần, test bằng ví dụ 6.2 dùng chung với React
/// (<c>frontend/src/calculations/moneyExamples.json</c>). Máy chủ luôn tính lại bằng hàm này, không lấy số tiền app gửi.
/// </summary>
public static class OrderPricing
{
    public const decimal MaxQuantity = 9_999.999m;
    public const decimal MaxPercent = 100m;

    // Số lượng tối đa 3 số lẻ (5.3), phần trăm tối đa 2 số lẻ (5.2): nhân với số này mà còn phần lẻ là quá
    private const decimal ThreeDecimalPlacesScale = 1_000m;
    private const decimal TwoDecimalPlacesScale = 100m;

    public static OrderPrice Calculate(IReadOnlyList<LinePriceInput> lines, OrderDiscount? orderDiscount)
    {
        var discountedPrices = lines.Select(line => DiscountedPrice(line.UnitPrice, line.Discount)).ToList();
        var listAmounts = lines.Select(line => MoneyRounding.ToWholeDong(line.Quantity * line.UnitPrice)).ToList();
        var lineAmounts = lines.Select((line, index) => MoneyRounding.ToWholeDong(line.Quantity * discountedPrices[index])).ToList();
        var totalLineAmount = lineAmounts.Sum();
        var orderDiscountAmount = OrderDiscountAmount(totalLineAmount, orderDiscount);
        var allocations = AllocateOrderDiscount(orderDiscountAmount, lineAmounts);

        var linePrices = lines.Select((_, index) => new LinePrice(
            discountedPrices[index],
            listAmounts[index],
            lineAmounts[index],
            allocations[index],
            lineAmounts[index] - allocations[index])).ToList();
        return new OrderPrice(linePrices, listAmounts.Sum(), totalLineAmount, orderDiscountAmount, totalLineAmount - orderDiscountAmount);
    }

    /// <summary>Số lượng lớn hơn 0, tối đa 9.999,999, tối đa 3 số lẻ (5.3); sản phẩm tắt số lượng lẻ thì phải nguyên (F07).</summary>
    public static void RequireValidQuantity(decimal quantity, bool allowsFractionalQuantity, string productName)
    {
        if (quantity <= 0 || quantity > MaxQuantity || quantity * ThreeDecimalPlacesScale % 1 != 0)
        {
            throw SalesErrors.InvalidQuantity();
        }

        if (!allowsFractionalQuantity && quantity % 1 != 0)
        {
            throw SalesErrors.FractionalQuantityNotAllowed(productName);
        }
    }

    /// <summary>
    /// Quy tắc 1: giá mới = đơn giá − mức giảm; giảm % thì làm tròn giá mới; nhập giá mới thì giá mới là chuẩn.
    /// Giá mới phải từ 0 đến đơn giá.
    /// </summary>
    public static long DiscountedPrice(long unitPrice, LineDiscount? discount)
    {
        var discountedPrice = discount switch
        {
            null => unitPrice,
            AmountLineDiscount amount => unitPrice - amount.Amount,
            PercentLineDiscount percent when IsValidPercent(percent.Percent) =>
                MoneyRounding.ToWholeDong(unitPrice * (MaxPercent - percent.Percent) / MaxPercent),
            PercentLineDiscount => throw SalesErrors.InvalidLineDiscount(),
            NewPriceLineDiscount newPrice => newPrice.NewPrice,
            _ => throw new InvalidOperationException($"Chưa tính giá cho kiểu giảm {discount.GetType().Name}."),
        };

        if (discountedPrice < 0 || discountedPrice > unitPrice)
        {
            throw SalesErrors.InvalidLineDiscount();
        }

        return discountedPrice;
    }

    /// <summary>Quy tắc 4: giảm % làm tròn theo tổng thành tiền; giảm VNĐ vượt tổng thì báo lỗi, chưa cho thanh toán.</summary>
    private static long OrderDiscountAmount(long totalLineAmount, OrderDiscount? orderDiscount)
    {
        var amount = orderDiscount switch
        {
            null => 0,
            AmountOrderDiscount fixedAmount when fixedAmount.Amount >= 0 => fixedAmount.Amount,
            PercentOrderDiscount percent when IsValidPercent(percent.Percent) =>
                MoneyRounding.ToWholeDong(totalLineAmount * percent.Percent / MaxPercent),
            _ => throw SalesErrors.InvalidOrderDiscount(),
        };

        if (amount > totalLineAmount)
        {
            throw SalesErrors.OrderDiscountTooLarge();
        }

        return amount;
    }

    /// <summary>
    /// Quy tắc 5: chia theo tỷ lệ thành tiền, mỗi phần làm tròn. Phần lệch chia từng 1đ, mỗi dòng một lượt, từ dòng có
    /// thành tiền lớn nhất xuống, bằng nhau thì dòng đứng trước; bỏ qua dòng mà phần được chia sẽ âm hoặc vượt thành tiền;
    /// hết lượt còn lệch thì quay lại từ đầu. Tổng thành tiền bằng 0 thì mọi phần bằng 0.
    /// </summary>
    private static long[] AllocateOrderDiscount(long orderDiscountAmount, List<long> lineAmounts)
    {
        var shares = new long[lineAmounts.Count];
        var totalLineAmount = lineAmounts.Sum();
        if (totalLineAmount == 0)
        {
            return shares;
        }

        for (var index = 0; index < lineAmounts.Count; index++)
        {
            shares[index] = MoneyRounding.ToWholeDong((decimal)orderDiscountAmount * lineAmounts[index] / totalLineAmount);
        }

        var difference = orderDiscountAmount - shares.Sum();
        var step = Math.Sign(difference);
        var order = Enumerable.Range(0, lineAmounts.Count)
            .OrderByDescending(index => lineAmounts[index])
            .ThenBy(index => index)
            .ToList();

        // Giảm cả đơn không vượt tổng thành tiền nên luôn còn dòng nhận được phần lệch; vòng lặp chắc chắn dừng
        while (difference != 0)
        {
            foreach (var index in order)
            {
                if (difference == 0)
                {
                    break;
                }

                var adjusted = shares[index] + step;
                if (adjusted < 0 || adjusted > lineAmounts[index])
                {
                    continue;
                }

                shares[index] = adjusted;
                difference -= step;
            }
        }

        return shares;
    }

    private static bool IsValidPercent(decimal percent) =>
        percent >= 0 && percent <= MaxPercent && percent * TwoDecimalPlacesScale % 1 == 0;
}
