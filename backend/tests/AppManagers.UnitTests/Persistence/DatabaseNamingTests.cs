using AppManagers.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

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

    [Fact]
    public void TablesWithTheSameNameInTwoSchemasGetDifferentConstraintNames()
    {
        var model = BuildModelWithTwoFundsTables();

        var carWashFunds = model.FindEntityType(typeof(CarWashFund))!;
        var rentalFunds = model.FindEntityType(typeof(RentalFund))!;

        // Bảng không khai schema giữ tên cũ, nên ràng buộc của rửa xe không đổi (L2)
        Assert.Equal("pk_funds", carWashFunds.FindPrimaryKey()!.GetName());
        Assert.Equal("ux_funds_name", carWashFunds.GetIndexes().Single().GetDatabaseName());
        Assert.Equal("pk_rental_funds", rentalFunds.FindPrimaryKey()!.GetName());
        Assert.Equal("ux_rental_funds_name", rentalFunds.GetIndexes().Single().GetDatabaseName());
    }

    [Fact]
    public void QualifiedNameAlwaysNamesTheSchema()
    {
        var model = BuildModelWithTwoFundsTables();

        // Câu SQL ghép tên trần "funds" sẽ trúng bảng nào tuỳ search_path (L1)
        Assert.Equal("\"public\".\"funds\"", DatabaseTables.QualifiedName(model.FindEntityType(typeof(CarWashFund))!));
        Assert.Equal("\"rental\".\"funds\"", DatabaseTables.QualifiedName(model.FindEntityType(typeof(RentalFund))!));
    }

    private static IMutableModel BuildModelWithTwoFundsTables()
    {
        var builder = new ModelBuilder();
        builder.Entity<CarWashFund>(entity =>
        {
            entity.ToTable("funds");
            entity.HasKey(fund => fund.Id);
            entity.HasIndex(fund => fund.Name).IsUnique();
        });
        builder.Entity<RentalFund>(entity =>
        {
            entity.ToTable("funds", "rental");
            entity.HasKey(fund => fund.Id);
            entity.HasIndex(fund => fund.Name).IsUnique();
        });

        DatabaseNaming.Apply(builder.Model);
        return builder.Model;
    }

    private sealed record CarWashFund(long Id, string Name);

    private sealed record RentalFund(long Id, string Name);
}
