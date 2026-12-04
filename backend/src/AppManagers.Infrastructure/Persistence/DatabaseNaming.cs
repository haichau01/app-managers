using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Quy ước chung cho mọi bảng, để từng cấu hình EF không phải lặp lại (mục 7 thiết kế source base):
/// cột, khoá, chỉ mục đặt tên snake_case; enum lưu thành chuỗi CHỮ_HOA kèm CHECK chỉ nhận giá trị có trong enum.
/// Tên bảng do từng cấu hình đặt theo từ vựng, vì bảng số nhiều không suy ra được từ tên entity.
/// </summary>
public static class DatabaseNaming
{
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

        // Tên khoá, chỉ mục mặc định lấy từ tên cột, nên đặt sau khi đã đổi tên cột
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
        property.SetMaxLength(databaseValues.Max(value => value.Length));

        var tableName = entityType.GetTableName();
        var columnName = property.GetColumnName();
        var allowedValues = string.Join(", ", databaseValues.Select(value => $"'{value}'"));
        entityType.AddCheckConstraint($"ck_{tableName}_{columnName}", $"\"{columnName}\" IN ({allowedValues})");
    }

    private static void NameKeysAndIndexes(IMutableEntityType entityType)
    {
        var tableName = entityType.GetTableName();

        foreach (var key in entityType.GetKeys())
        {
            var columns = string.Join("_", key.Properties.Select(property => property.GetColumnName()));
            key.SetName(key.IsPrimaryKey() ? $"pk_{tableName}" : $"ak_{tableName}_{columns}");
        }

        foreach (var foreignKey in entityType.GetForeignKeys())
        {
            var columns = string.Join("_", foreignKey.Properties.Select(property => property.GetColumnName()));
            foreignKey.SetConstraintName($"fk_{tableName}_{columns}");
        }

        foreach (var index in entityType.GetIndexes())
        {
            var columns = string.Join("_", index.Properties.Select(property => property.GetColumnName()));
            var prefix = index.IsUnique ? "ux" : "ix";
            index.SetDatabaseName(index.Name is null ? $"{prefix}_{tableName}_{columns}" : index.Name);
        }
    }
}
