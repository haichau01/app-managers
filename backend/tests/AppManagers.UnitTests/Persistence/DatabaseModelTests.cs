using AppManagers.Infrastructure.Persistence;
using CarWash.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AppManagers.UnitTests.Persistence;

/// <summary>
/// Tên bảng, cột trong model EF phải lấy từ từ vựng (CLAUDE.md, "Đặt tên"), để một khái niệm chỉ có một tên.
/// Chỉ dựng model, không kết nối cơ sở dữ liệu.
/// </summary>
public sealed class DatabaseModelTests
{
    // Mục 13.1: giai đoạn 1 tạo đủ bảng của mục 9.3
    private const int TableCountInSection93 = 21;

    private static readonly IModel Model = BuildModel();

    [Fact]
    public void ModelHasExactlyTheTablesOfTheGlossary()
    {
        var tables = TableNames().Order().ToList();

        Assert.Equal(GlossaryNames.Tables.Order(), tables);
        Assert.Equal(TableCountInSection93, tables.Count);
    }

    [Fact]
    public void EveryColumnIsNamedInTheGlossary()
    {
        var unknownColumns = Model
            .GetEntityTypes()
            .SelectMany(entityType => entityType.GetProperties()
                .Where(property => !IsNamedInGlossary(property))
                .Select(property => $"{entityType.GetTableName()}.{property.GetColumnName()}"))
            .Order()
            .ToList();

        Assert.Empty(unknownColumns);
    }

    private static IEnumerable<string> TableNames() =>
        Model.GetEntityTypes().Select(entityType => entityType.GetTableName()!);

    private static bool IsNamedInGlossary(IProperty property) =>
        GlossaryNames.Columns.Contains(property.GetColumnName()) || IsDefaultForeignKeyName(property);

    // Từ vựng: khoá ngoại không có tên riêng thì là tên entity được trỏ tới + "_id" (order_id, fund_id)
    private static bool IsDefaultForeignKeyName(IProperty property) =>
        property
            .GetContainingForeignKeys()
            .Any(foreignKey => property.GetColumnName() == $"{SnakeCase.FromPascalCase(foreignKey.PrincipalEntityType.ClrType.Name)}_id");

    private static IModel BuildModel()
    {
        // Chuỗi kết nối chỉ để chọn PostgreSQL; dựng model không mở kết nối
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql("Host=unused").Options;
        using var context = new AppDbContext(options, [new EntityConfigurationAssembly(typeof(CarWashInfrastructureSetup).Assembly)]);
        return context.GetService<IDesignTimeModel>().Model;
    }
}
