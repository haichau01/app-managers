using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Quy ước chung cho mọi bảng, để từng cấu hình EF không phải lặp lại (mục 7 thiết kế source base):
/// cột, khoá, chỉ mục đặt tên snake_case; enum lưu thành chuỗi CHỮ_HOA kèm CHECK chỉ nhận giá trị có trong enum.
/// Tên bảng do từng cấu hình đặt theo từ vựng, vì bảng số nhiều không suy ra được từ tên entity.
/// Tên chỉ mục, ràng buộc CHECK mà cấu hình đã đặt thì giữ nguyên. Tên cột, bộ chuyển enum và tên khoá ngoại
/// thì luôn đặt lại ở đây: cấu hình không dùng HasColumnName, HasConversion, HasConstraintName.
/// </summary>
public static class DatabaseNaming
{
    // Như mang_kinh_doanh ở mục 9.3 (chuỗi 30); thêm giá trị enum sau này không phải nới cột
    private const int EnumColumnLength = 30;

    public static void Apply(IMutableModel model)
    {
        foreach (var entityType in model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(SnakeCase.FromPascalCase(property.Name));
                StoreEnumAsCheckedString(entityType, property);
            }
        }

        // Tên khoá, chỉ mục ghép từ tên cột, nên đặt sau khi đã đổi tên cột
        foreach (var entityType in model.GetEntityTypes())
        {
            NameKeysAndIndexes(entityType);
        }
    }

    private static void StoreEnumAsCheckedString(IMutableEntityType entityType, IMutableProperty property)
    {
        var enumType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        if (!enumType.IsEnum)
        {
            return;
        }

        var converterType = typeof(UpperSnakeCaseEnumConverter<>).MakeGenericType(enumType);
        var databaseValues = EnumDatabaseValues.AllOf(enumType);

        property.SetValueConverter((ValueConverter)Activator.CreateInstance(converterType)!);
        property.SetMaxLength(EnumColumnLength);

        var tableName = DatabaseTables.ConstraintNameBase(entityType);
        var columnName = property.GetColumnName();
        var allowedValues = string.Join(", ", databaseValues.Select(value => $"'{value}'"));
        entityType.AddCheckConstraint($"ck_{tableName}_{columnName}", $"{columnName} IN ({allowedValues})");
    }

    private static void NameKeysAndIndexes(IMutableEntityType entityType)
    {
        var tableName = DatabaseTables.ConstraintNameBase(entityType);

        foreach (var key in entityType.GetKeys())
        {
            key.SetName(key.IsPrimaryKey() ? $"pk_{tableName}" : $"ak_{tableName}_{JoinColumns(key.Properties)}");
        }

        foreach (var foreignKey in entityType.GetForeignKeys())
        {
            foreignKey.SetConstraintName($"fk_{tableName}_{JoinColumns(foreignKey.Properties)}");
        }

        foreach (var index in entityType.GetIndexes())
        {
            if (HasExplicitName(index))
            {
                continue;
            }

            var prefix = index.IsUnique ? "ux" : "ix";
            index.SetDatabaseName($"{prefix}_{tableName}_{JoinColumns(index.Properties)}");
        }
    }

    // HasIndex(..., "tên") hoặc HasDatabaseName("tên")
    private static bool HasExplicitName(IMutableIndex index) =>
        index.Name is not null || index.FindAnnotation(RelationalAnnotationNames.Name) is not null;

    private static string JoinColumns(IEnumerable<IMutableProperty> properties) =>
        string.Join("_", properties.Select(property => property.GetColumnName()));
}
