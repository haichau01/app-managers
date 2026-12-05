using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppManagers.UnitTests.Common;

/// <summary>Đọc frontend/src/calculations/moneyExamples.json, bộ ví dụ tính tiền dùng chung với test React (mục 16.2).</summary>
public static class MoneyExamples
{
    // Số lẻ trong file là chuỗi như JSON của API, để không qua số thực
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private static readonly Lazy<ExampleFile> File = new(Load);

    public static IEnumerable<TheoryDataRow<RoundingExample>> Rounding() =>
        File.Value.Rounding.Select(example => new TheoryDataRow<RoundingExample>(example) { TestDisplayName = example.Name });

    public static IEnumerable<TheoryDataRow<DiscountedPriceExample>> DiscountedPrice() =>
        File.Value.DiscountedPrice.Select(example => new TheoryDataRow<DiscountedPriceExample>(example) { TestDisplayName = example.Name });

    public static IEnumerable<TheoryDataRow<OrderPricingExample>> OrderPricing() =>
        File.Value.OrderPricing.Select(example => new TheoryDataRow<OrderPricingExample>(example) { TestDisplayName = example.Name });

    public static IEnumerable<TheoryDataRow<PaymentSettlementExample>> PaymentSettlement() =>
        File.Value.PaymentSettlement.Select(example => new TheoryDataRow<PaymentSettlementExample>(example) { TestDisplayName = example.Name });

    private static ExampleFile Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "moneyExamples.json");
        return JsonSerializer.Deserialize<ExampleFile>(System.IO.File.ReadAllText(path), Options)
            ?? throw new InvalidOperationException("File ví dụ tính tiền trống.");
    }

    private sealed record ExampleFile(
        IReadOnlyList<RoundingExample> Rounding,
        IReadOnlyList<DiscountedPriceExample> DiscountedPrice,
        IReadOnlyList<OrderPricingExample> OrderPricing,
        IReadOnlyList<PaymentSettlementExample> PaymentSettlement);
}

public sealed record RoundingExample(string Name, decimal Amount, long Expected);

/// <summary>Kiểu giảm như JSON của API: "AMOUNT", "PERCENT" hoặc không giảm.</summary>
public sealed record DiscountedPriceExample(string Name, long SalePrice, string? DiscountType, string? DiscountValue, long Expected);

/// <summary>Một dòng đơn như JSON của API: số lượng là chuỗi; kiểu giảm "AMOUNT", "PERCENT", "NEW_PRICE" hoặc không giảm.</summary>
public sealed record OrderLineExample(decimal Quantity, long UnitPrice, string? DiscountType, string? DiscountValue);

public sealed record OrderLineResultExample(long DiscountedPrice, long ListAmount, long LineAmount, long AllocatedOrderDiscount, long NetRevenue);

public sealed record OrderResultExample(
    IReadOnlyList<OrderLineResultExample> Lines,
    long TotalListAmount,
    long TotalLineAmount,
    long OrderDiscountAmount,
    long AmountDue);

/// <summary>Mục 6.1 quy tắc 1–7. Có <see cref="Expected"/> hoặc <see cref="ExpectedError"/> (mã lỗi).</summary>
public sealed record OrderPricingExample(
    string Name,
    IReadOnlyList<OrderLineExample> Lines,
    string? OrderDiscountType,
    string? OrderDiscountValue,
    OrderResultExample? Expected,
    string? ExpectedError);

public sealed record PaymentSettlementResultExample(long ChangeAmount, long CashKept);

/// <summary>Mục 6.1 quy tắc 13–15. Có <see cref="Expected"/> hoặc <see cref="ExpectedError"/> (mã lỗi).</summary>
public sealed record PaymentSettlementExample(
    string Name,
    long AmountDue,
    long? CashReceived,
    IReadOnlyList<long> NonCashAmounts,
    PaymentSettlementResultExample? Expected,
    string? ExpectedError);
