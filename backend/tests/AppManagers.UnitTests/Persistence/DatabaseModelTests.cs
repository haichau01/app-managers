using System.Text;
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

    private const int PostgreSqlMaxIdentifierBytes = 63;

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
                .Select(property => $"{DatabaseTables.QualifiedName(entityType)}.{property.GetColumnName()}"))
            .Order()
            .ToList();

        Assert.Empty(unknownColumns);
    }

    [Fact]
    public void ConstraintAndIndexNamesAreUniqueAndFitPostgreSqlLimit()
    {
        var names = ConstraintAndIndexNames().ToList();
        var tooLongNames = names.Where(name => Encoding.UTF8.GetByteCount(name) > PostgreSqlMaxIdentifierBytes).ToList();
        var duplicateNames = names.GroupBy(name => name).Where(group => group.Count() > 1).Select(group => group.Key).ToList();

        // PostgreSQL tự cắt tên quá 63 byte, cắt xong hai tên có thể trùng; UnitOfWork nhận diện ràng buộc theo tên (L2)
        Assert.Empty(tooLongNames);
        Assert.Empty(duplicateNames);
    }

    private static IEnumerable<string> ConstraintAndIndexNames() =>
        Model.GetEntityTypes().SelectMany(entityType =>
            entityType.GetKeys().Select(key => key.GetName()!)
                .Concat(entityType.GetForeignKeys().Select(foreignKey => foreignKey.GetConstraintName()!))
                .Concat(entityType.GetIndexes().Select(index => index.GetDatabaseName()!))
                .Concat(entityType.GetCheckConstraints().Select(check => check.Name!)));

#pragma warning disable RS0030 // Từ vựng ghi tên bảng không kèm schema; ở đây chỉ so tên, không ghép vào câu SQL
    private static IEnumerable<string> TableNames() =>
        Model.GetEntityTypes().Select(entityType => entityType.GetTableName()!);
#pragma warning restore RS0030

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
