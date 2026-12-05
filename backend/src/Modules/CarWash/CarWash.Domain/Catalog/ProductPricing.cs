using System.Diagnostics;
using AppManagers.Shared.Common;

namespace CarWash.Domain.Catalog;

/// <summary>Giá bán và giá sau giảm của sản phẩm (mục 5.2, 6.1 quy tắc 1).</summary>
public static class ProductPricing
{
    public const long MaxSalePrice = 999_999_999;

    private const decimal WholePercent = 100m;

    /// <summary>Giá bán từ 0 đến 999.999.999; giảm VNĐ không quá giá bán, để giá sau giảm không âm.</summary>
    public static void RequireValidPrice(long salePrice, ProductDiscount? discount)
    {
        if (salePrice < 0 || salePrice > MaxSalePrice)
        {
            throw ProductErrors.SalePriceOutOfRange();
        }

        if (discount is AmountDiscount amountDiscount && amountDiscount.Amount > salePrice)
        {
            throw ProductErrors.DiscountAmountOutOfRange();
        }
    }

    /// <summary>Giảm VNĐ: giá bán trừ mức giảm. Giảm %: làm tròn giá mới (mục 6.1 quy tắc 1).</summary>
    public static long DiscountedPrice(long salePrice, ProductDiscount? discount) => discount switch
    {
        null => salePrice,
        AmountDiscount amountDiscount => salePrice - amountDiscount.Amount,
        PercentDiscount percentDiscount =>
            MoneyRounding.ToWholeDong(salePrice * (WholePercent - percentDiscount.Percent) / WholePercent),
        _ => throw new UnreachableException($"Chưa tính giá cho kiểu giảm {discount.GetType().Name}."),
    };
}
