using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Nơi duy nhất đọc tên bảng từ model EF. Phòng trọ có bảng trùng tên với rửa xe trong schema riêng
/// (`rental.funds` và `funds`), nên câu SQL phải luôn ghi schema, nếu không sẽ xoá hoặc khoá nhầm bảng.
/// </summary>
public static class DatabaseTables
{
    /// <summary>Schema của bảng không khai schema (bảng phần chung và rửa xe).</summary>
    public const string DefaultSchema = "public";

    /// <summary>"schema"."bảng", để ghép vào câu SQL: bảng rửa xe ra "public"."funds".</summary>
    public static string QualifiedName(IReadOnlyEntityType entityType) =>
        $"\"{SchemaOf(entityType)}\".\"{TableOf(entityType)}\"";

    public static string SchemaOf(IReadOnlyEntityType entityType) => entityType.GetSchema() ?? DefaultSchema;

    /// <summary>
    /// Gốc tên khoá, chỉ mục, CHECK: "schema_bảng" khi bảng có schema, để hai bảng `funds` không cùng có `pk_funds`.
    /// Bảng không khai schema giữ tên bảng, nên tên ràng buộc của rửa xe không đổi.
    /// </summary>
    public static string ConstraintNameBase(IReadOnlyEntityType entityType) =>
        entityType.GetSchema() is { } schema ? $"{schema}_{TableOf(entityType)}" : TableOf(entityType);

#pragma warning disable RS0030 // Nơi duy nhất được đọc tên bảng không kèm schema
    private static string TableOf(IReadOnlyEntityType entityType) =>
        entityType.GetTableName()
        ?? throw new InvalidOperationException($"{entityType.DisplayName()} không gắn với bảng nào.");
#pragma warning restore RS0030
}
