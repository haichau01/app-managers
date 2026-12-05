namespace CarWash.Domain.Sales;

/// <summary>
/// Giảm giá của một dòng đơn, tính trên một đơn vị, theo cách người dùng đã nhập (mục 6.1 quy tắc 1; 9.3 dong_don_hang.kieu_giam).
/// Kiểm tra mức giảm so với đơn giá ở <see cref="OrderPricing"/>.
/// </summary>
public abstract record LineDiscount
{
    private protected LineDiscount()
    {
    }

    public abstract LineDiscountType Type { get; }

    public static LineDiscount ByAmount(long amount) => new AmountLineDiscount(amount);

    public static LineDiscount ByPercent(decimal percent) => new PercentLineDiscount(percent);

    /// <summary>Người dùng nhập giá mới: giá mới là chuẩn (quy tắc 1).</summary>
    public static LineDiscount ByNewPrice(long newPrice) => new NewPriceLineDiscount(newPrice);
}

public sealed record AmountLineDiscount(long Amount) : LineDiscount
{
    public override LineDiscountType Type => LineDiscountType.Amount;
}

public sealed record PercentLineDiscount(decimal Percent) : LineDiscount
{
    public override LineDiscountType Type => LineDiscountType.Percent;
}

public sealed record NewPriceLineDiscount(long NewPrice) : LineDiscount
{
    public override LineDiscountType Type => LineDiscountType.NewPrice;
}
