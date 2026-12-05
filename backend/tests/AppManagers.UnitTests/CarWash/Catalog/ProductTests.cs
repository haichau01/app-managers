using AppManagers.Shared.Common;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace AppManagers.UnitTests.CarWash.Catalog;

public sealed class ProductTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 3, 0, 0, TimeSpan.Zero);
    private const long OilCategoryId = 5;

    [Fact]
    public void NewProductKeepsDiscountAndUnaccentedName()
    {
        var details = Details(name: "Nhớt Đỏ", discount: ProductDiscount.ByAmount(10_000));

        var product = Product.Create("SP000001", details, ProductStatus.OnSale, Now);

        Assert.Equal("nhot do", product.UnaccentedName);
        Assert.Equal(DiscountType.Amount, product.DiscountType);
        Assert.Equal(10_000, product.DiscountAmount);
        Assert.Null(product.DiscountPercent);
        Assert.Equal(ProductDiscount.ByAmount(10_000), product.Discount);
    }

    [Fact]
    public void UpdatingFromAmountToPercentClearsTheAmount()
    {
        var product = Product.Create("SP000001", Details(discount: ProductDiscount.ByAmount(10_000)), ProductStatus.OnSale, Now);

        product.Update(Details(discount: ProductDiscount.ByPercent(10m)), Now);

        Assert.Equal(DiscountType.Percent, product.DiscountType);
        Assert.Null(product.DiscountAmount);
        Assert.Equal(10m, product.DiscountPercent);
    }

    // T34: bật Nhập giá khi bán thì giảm giá mặc định bị xoá khi lưu
    [Fact]
    public void PriceAtSaleDropsTheDefaultDiscount()
    {
        var details = Details(discount: ProductDiscount.ByPercent(10m), requiresPriceAtSale: true);

        Assert.Null(details.Discount);
    }

    [Fact]
    public void PriceAtSaleIgnoresAnAmountDiscountAboveThePrice()
    {
        var details = Details(salePrice: 10_000, discount: ProductDiscount.ByAmount(50_000), requiresPriceAtSale: true);

        Assert.Null(details.Discount);
    }

    // T38: giảm 0đ hoặc 0% coi như không giảm, dòng đơn không ghi "Giảm 0đ"
    [Fact]
    public void ZeroAmountDiscountMeansNoDiscount()
    {
        var details = Details(discount: ProductDiscount.ByAmount(0));

        Assert.Null(details.Discount);
    }

    [Fact]
    public void ZeroPercentDiscountMeansNoDiscount()
    {
        var details = Details(discount: ProductDiscount.ByPercent(0m));

        Assert.Null(details.Discount);
    }

    [Fact]
    public void DiscontinueAndResumeChangeStatus()
    {
        var product = Product.Create("SP000001", Details(), ProductStatus.OnSale, Now);

        product.Discontinue(Now);
        var afterDiscontinue = product.Status;
        product.Resume(Now);

        Assert.Equal(ProductStatus.Discontinued, afterDiscontinue);
        Assert.Equal(ProductStatus.OnSale, product.Status);
    }

    [Theory]
    [InlineData("  lít  ", "lít")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void UnitIsTrimmedAndBlankBecomesNone(string? unit, string? expected)
    {
        var details = Details(unit: unit);

        Assert.Equal(expected, details.Unit);
    }

    [Fact]
    public void UnitLongerThanTwentyCharactersIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() => Details(unit: new string('l', ProductDetails.MaxUnitLength + 1)));

        Assert.Equal(ProductErrors.InvalidUnitCode, error.Code);
    }

    [Fact]
    public void EmptyNameIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() => Details(name: "  "));

        Assert.Equal(NameRules.InvalidNameCode, error.Code);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("12500.1234")]
    public void CostPriceFromZeroWithUpToFourDecimalsIsAccepted(string costPrice)
    {
        var details = Details(costPrice: decimal.Parse(costPrice, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(decimal.Parse(costPrice, System.Globalization.CultureInfo.InvariantCulture), details.CostPrice);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1.23456")]
    [InlineData("100000000000")]
    public void CostPriceNegativeTooPreciseOrTooLargeIsRejected(string costPrice)
    {
        var value = decimal.Parse(costPrice, System.Globalization.CultureInfo.InvariantCulture);

        var error = Assert.Throws<BusinessRuleException>(() => Details(costPrice: value));

        Assert.Equal(ProductErrors.InvalidPriceCode, error.Code);
    }

    private static ProductDetails Details(
        string name = "Nhớt",
        long salePrice = 280_000,
        ProductDiscount? discount = null,
        string? unit = "lít",
        bool requiresPriceAtSale = false,
        decimal costPrice = 0) =>
        ProductDetails.Create(
            OilCategoryId,
            name,
            salePrice,
            discount,
            unit,
            allowsFractionalQuantity: true,
            requiresPriceAtSale,
            costPrice);
}
