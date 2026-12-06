using System.Globalization;
using AppManagers.Shared.Common;
using AppManagers.UnitTests.Common;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;

namespace AppManagers.UnitTests.CarWash.Sales;

/// <summary>Ví dụ 6.2 và các biên của quy tắc 1–7, dùng chung với test React (moneyExamples.json).</summary>
public sealed class OrderPricingTests
{
    [Theory]
    [MemberData(nameof(MoneyExamples.OrderPricing), MemberType = typeof(MoneyExamples))]
    public void SharedExampleMatches(OrderPricingExample example)
    {
        var lines = example.Lines.Select(line => new LinePriceInput(line.Quantity, line.UnitPrice, ToLineDiscount(line))).ToList();
        var orderDiscount = ToOrderDiscount(example.OrderDiscountType, example.OrderDiscountValue);

        if (example.ExpectedError is { } expectedError)
        {
            var error = Assert.Throws<BusinessRuleException>(() => OrderPricing.Calculate(lines, orderDiscount));
            Assert.Equal(expectedError, error.Code);
            return;
        }

        var price = OrderPricing.Calculate(lines, orderDiscount);

        var expected = example.Expected!;
        Assert.Equal(
            expected.Lines,
            price.Lines.Select(line => new OrderLineResultExample(
                line.DiscountedPrice,
                line.ListAmount,
                line.LineAmount,
                line.AllocatedOrderDiscount,
                line.NetRevenue)));
        Assert.Equal(expected.TotalListAmount, price.TotalListAmount);
        Assert.Equal(expected.TotalLineAmount, price.TotalLineAmount);
        Assert.Equal(expected.OrderDiscountAmount, price.OrderDiscountAmount);
        Assert.Equal(expected.AmountDue, price.AmountDue);
    }

    // NT02: 5.5 lít đọc là năm lít rưỡi
    [Theory]
    [InlineData("5.5")]
    [InlineData("0.001")]
    [InlineData("9999.999")]
    public void FractionalQuantityIsAcceptedWhenTheProductAllowsIt(string quantity) =>
        QuantityRules.RequireValid(decimal.Parse(quantity, CultureInfo.InvariantCulture), allowsFractionalQuantity: true, "Nhớt (lít)");

    // Mục 5.3: lớn hơn 0, tối đa 9.999,999, tối đa 3 chữ số sau dấu phẩy
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.1234")]
    [InlineData("10000")]
    public void QuantityOutsideTheRulesIsRejected(string quantity)
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            QuantityRules.RequireValid(decimal.Parse(quantity, CultureInfo.InvariantCulture), allowsFractionalQuantity: true, "Nhớt"));

        Assert.Equal(QuantityRules.InvalidQuantityCode, error.Code);
    }

    // TC F07: sản phẩm tắt số lượng lẻ, nhập 1,5 bị báo lỗi
    [Fact]
    public void FractionalQuantityIsRejectedWhenTheProductDoesNotAllowIt()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            QuantityRules.RequireValid(1.5m, allowsFractionalQuantity: false, "Trọn gói 7"));

        Assert.Equal(QuantityRules.FractionalQuantityNotAllowedCode, error.Code);
    }

    [Fact]
    public void PercentWithMoreThanTwoDecimalsIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() => OrderPricing.DiscountedPrice(100_000, LineDiscount.ByPercent(10.555m)));

        Assert.Equal(SalesErrors.InvalidLineDiscountCode, error.Code);
    }

    [Theory]
    [MemberData(nameof(MoneyExamples.PaymentSettlement), MemberType = typeof(MoneyExamples))]
    public void SharedPaymentExampleMatches(PaymentSettlementExample example)
    {
        // Trả thiếu không phải lỗi của phép tính: còn thiếu thì đơn phải ghi nợ (quy tắc 14), giống React
        if (example.ExpectedError == SalesErrors.PaymentShortCode)
        {
            Assert.True(PaymentSettlement.Settle(example.AmountDue, example.CashReceived, example.NonCashAmounts).Shortfall > 0);
            return;
        }

        if (example.ExpectedError is { } expectedError)
        {
            var error = Assert.Throws<BusinessRuleException>(() =>
                PaymentSettlement.Settle(example.AmountDue, example.CashReceived, example.NonCashAmounts));
            Assert.Equal(expectedError, error.Code);
            return;
        }

        var result = PaymentSettlement.Settle(example.AmountDue, example.CashReceived, example.NonCashAmounts);

        Assert.Equal(example.Expected!.ChangeAmount, result.ChangeAmount);
        Assert.Equal(example.Expected.CashKept, result.CashKept);
    }

    private static LineDiscount? ToLineDiscount(OrderLineExample line) => line.DiscountType switch
    {
        null => null,
        "AMOUNT" => LineDiscount.ByAmount(long.Parse(line.DiscountValue!, CultureInfo.InvariantCulture)),
        "PERCENT" => LineDiscount.ByPercent(decimal.Parse(line.DiscountValue!, CultureInfo.InvariantCulture)),
        "NEW_PRICE" => LineDiscount.ByNewPrice(long.Parse(line.DiscountValue!, CultureInfo.InvariantCulture)),
        _ => throw new InvalidOperationException($"Kiểu giảm lạ trong file ví dụ: {line.DiscountType}"),
    };

    private static OrderDiscount? ToOrderDiscount(string? type, string? value) => type switch
    {
        null => null,
        "AMOUNT" => OrderDiscount.ByAmount(long.Parse(value!, CultureInfo.InvariantCulture)),
        "PERCENT" => OrderDiscount.ByPercent(decimal.Parse(value!, CultureInfo.InvariantCulture)),
        _ => throw new InvalidOperationException($"Kiểu giảm cả đơn lạ trong file ví dụ: {type}"),
    };
}
