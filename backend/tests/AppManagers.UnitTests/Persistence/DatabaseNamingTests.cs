using AppManagers.Infrastructure.Persistence;

namespace AppManagers.UnitTests.Persistence;

/// <summary>Tên cột và giá trị enum trong cơ sở dữ liệu phải khớp từ vựng (mục 7 thiết kế source base).</summary>
public sealed class DatabaseNamingTests
{
    private enum SampleFundEntryKind
    {
        Sale,
        DebtCollection,
        OtherIn,
    }

    [Theory]
    [InlineData("Id", "id")]
    [InlineData("PaymentAttemptId", "payment_attempt_id")]
    [InlineData("IsStockTracked", "is_stock_tracked")]
    [InlineData("RecreatedFromOrderId", "recreated_from_order_id")]
    [InlineData("Phone2", "phone2")]
    [InlineData("HTMLParser", "html_parser")]
    public void PascalCaseBecomesSnakeCase(string pascalCase, string expectedSnakeCase)
    {
        Assert.Equal(expectedSnakeCase, SnakeCase.FromPascalCase(pascalCase));
    }

    [Fact]
    public void EnumValuesBecomeUpperSnakeCase()
    {
        var databaseValues = EnumDatabaseValues.AllOf(typeof(SampleFundEntryKind));

        Assert.Equal(["SALE", "DEBT_COLLECTION", "OTHER_IN"], databaseValues);
    }

    [Fact]
    public void ConverterReadsBackTheSameEnumValue()
    {
        var converter = new UpperSnakeCaseEnumConverter<SampleFundEntryKind>();

        var databaseValue = converter.ConvertToProvider(SampleFundEntryKind.DebtCollection);
        var enumValue = converter.ConvertFromProvider("DEBT_COLLECTION");

        Assert.Equal("DEBT_COLLECTION", databaseValue);
        Assert.Equal(SampleFundEntryKind.DebtCollection, enumValue);
    }

    [Fact]
    public void ConverterRejectsUnknownDatabaseValue()
    {
        var converter = new UpperSnakeCaseEnumConverter<SampleFundEntryKind>();

        // Giá trị lạ không được lặng lẽ thành giá trị đầu tiên của enum
        Assert.Throws<InvalidOperationException>(() => converter.ConvertFromProvider("DebtCollection"));
    }
}
