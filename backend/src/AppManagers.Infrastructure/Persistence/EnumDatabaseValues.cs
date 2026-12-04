namespace AppManagers.Infrastructure.Persistence;

/// <summary>Giá trị enum trong cơ sở dữ liệu và JSON: CHỮ_HOA theo từ vựng, OrderStatus.Draft thành "DRAFT".</summary>
public static class EnumDatabaseValues
{
    public static string From(Enum value) => SnakeCase.FromPascalCase(value.ToString()).ToUpperInvariant();

    public static IReadOnlyList<string> AllOf(Type enumType) =>
        [.. Enum.GetValues(enumType).Cast<Enum>().Select(From)];
}
