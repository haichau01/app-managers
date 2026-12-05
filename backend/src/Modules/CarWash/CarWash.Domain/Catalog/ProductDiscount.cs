namespace CarWash.Domain.Catalog;

/// <summary>
/// Giảm giá mặc định của sản phẩm, tính trên một đơn vị (mục 5.2, 6.1 quy tắc 1). Tạo qua <see cref="ByAmount"/>
/// hoặc <see cref="ByPercent"/> để luôn hợp lệ. Mức giảm không quá giá bán do <see cref="ProductPricing"/> kiểm tra.
/// </summary>
public abstract record ProductDiscount
{
    public const decimal MaxPercent = 100m;

    // Nhân với số này mà còn phần lẻ thì phần trăm có quá 2 số lẻ (mục 5.2)
    private const decimal TwoDecimalPlacesScale = 100m;

    private protected ProductDiscount()
    {
    }

    /// <summary>Giảm 0đ hoặc 0%: không làm đổi giá (T38).</summary>
    public abstract bool IsZero { get; }

    public static AmountDiscount ByAmount(long amount)
    {
        if (amount < 0)
        {
            throw ProductErrors.DiscountAmountOutOfRange();
        }

        return new AmountDiscount(amount);
    }

    public static PercentDiscount ByPercent(decimal percent)
    {
        if (percent < 0 || percent > MaxPercent || HasMoreThanTwoDecimals(percent))
        {
            throw ProductErrors.DiscountPercentOutOfRange();
        }

        return new PercentDiscount(percent);
    }

    private static bool HasMoreThanTwoDecimals(decimal percent) => percent * TwoDecimalPlacesScale % 1 != 0;
}

/// <summary>Giảm một số đồng trên mỗi đơn vị.</summary>
public sealed record AmountDiscount : ProductDiscount
{
    internal AmountDiscount(long amount) => Amount = amount;

    public long Amount { get; }

    public override bool IsZero => Amount == 0;
}

/// <summary>Giảm theo phần trăm giá bán, tối đa 2 số lẻ.</summary>
public sealed record PercentDiscount : ProductDiscount
{
    internal PercentDiscount(decimal percent) => Percent = percent;

    public decimal Percent { get; }

    public override bool IsZero => Percent == 0;
}
