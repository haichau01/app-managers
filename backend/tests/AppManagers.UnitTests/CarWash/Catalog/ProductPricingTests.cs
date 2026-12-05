using System.Globalization;
using AppManagers.Shared.Common;
using AppManagers.UnitTests.Common;
using CarWash.Domain.Catalog;

namespace AppManagers.UnitTests.CarWash.Catalog;

public sealed class ProductPricingTests
{
    [Theory]
    [MemberData(nameof(MoneyExamples.DiscountedPrice), MemberType = typeof(MoneyExamples))]
    public void DiscountedPriceMatchesSharedExamples(DiscountedPriceExample example)
    {
        var discount = ToDiscount(example);

        var discountedPrice = ProductPricing.DiscountedPrice(example.SalePrice, discount);

        Assert.Equal(example.Expected, discountedPrice);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ProductPricing.MaxSalePrice)]
    public void SalePriceFromZeroToMaximumIsValid(long salePrice)
    {
        ProductPricing.RequireValidPrice(salePrice, discount: null);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(ProductPricing.MaxSalePrice + 1)]
    public void SalePriceOutsideRangeIsRejected(long salePrice)
    {
        var error = Assert.Throws<BusinessRuleException>(() => ProductPricing.RequireValidPrice(salePrice, discount: null));

        Assert.Equal(ProductErrors.InvalidPriceCode, error.Code);
    }

    [Fact]
    public void AmountDiscountAboveSalePriceIsRejected()
    {
        var discount = ProductDiscount.ByAmount(50_001);

        var error = Assert.Throws<BusinessRuleException>(() => ProductPricing.RequireValidPrice(50_000, discount));

        Assert.Equal(ProductErrors.InvalidDiscountCode, error.Code);
    }

    [Fact]
    public void NegativeAmountDiscountIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() => ProductDiscount.ByAmount(-1));

        Assert.Equal(ProductErrors.InvalidDiscountCode, error.Code);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("33.33")]
    [InlineData("33.330")]
    [InlineData("100")]
    public void PercentDiscountWithUpToTwoDecimalsIsAccepted(string percent)
    {
        var discount = ProductDiscount.ByPercent(decimal.Parse(percent, CultureInfo.InvariantCulture));

        Assert.Equal(decimal.Parse(percent, CultureInfo.InvariantCulture), discount.Percent);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("100.01")]
    [InlineData("33.333")]
    public void PercentDiscountOutsideRangeOrWithThreeDecimalsIsRejected(string percent)
    {
        var value = decimal.Parse(percent, CultureInfo.InvariantCulture);

        var error = Assert.Throws<BusinessRuleException>(() => ProductDiscount.ByPercent(value));

        Assert.Equal(ProductErrors.InvalidDiscountCode, error.Code);
    }

    private static ProductDiscount? ToDiscount(DiscountedPriceExample example) => example.DiscountType switch
    {
        null => null,
        "AMOUNT" => ProductDiscount.ByAmount(long.Parse(example.DiscountValue!, CultureInfo.InvariantCulture)),
        "PERCENT" => ProductDiscount.ByPercent(decimal.Parse(example.DiscountValue!, CultureInfo.InvariantCulture)),
        _ => throw new InvalidOperationException($"Kiểu giảm lạ trong file ví dụ: {example.DiscountType}"),
    };
}
