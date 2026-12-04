using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Lưu enum thành chuỗi CHỮ_HOA theo từ vựng (mục 7 thiết kế source base).
/// Giá trị lạ trong cơ sở dữ liệu thì báo lỗi, không lặng lẽ thành giá trị mặc định.
/// </summary>
public sealed class UpperSnakeCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => ToDatabaseValue(value),
    databaseValue => FromDatabaseValue(databaseValue))
    where TEnum : struct, Enum
{
    private static readonly Dictionary<TEnum, string> DatabaseValues = Enum
        .GetValues<TEnum>()
        .ToDictionary(value => value, value => EnumDatabaseValues.From(value));

    private static readonly Dictionary<string, TEnum> EnumValues = DatabaseValues
        .ToDictionary(pair => pair.Value, pair => pair.Key);

    private static string ToDatabaseValue(TEnum value) => DatabaseValues[value];

    private static TEnum FromDatabaseValue(string databaseValue) =>
        EnumValues.TryGetValue(databaseValue, out var value)
            ? value
            : throw new InvalidOperationException($"Giá trị '{databaseValue}' không thuộc {typeof(TEnum).Name}.");
}
