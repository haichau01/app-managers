using AppManagers.Shared.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;

namespace AppManagers.Infrastructure.Persistence.Records;

/// <summary>
/// Hàm chỉ dùng trong truy vấn EF, đổi dữ liệu sang cùng dạng với <c>AuditLogSearch.Text</c> ngay trong PostgreSQL.
/// Chỉ dùng hàm có sẵn của PostgreSQL nên không cần migration hay phần mở rộng unaccent.
/// shortcut: đọc lần lượt mọi dòng trong khoảng ngày, thêm cột có chỉ mục khi nhật ký lên tới hàng triệu dòng.
/// </summary>
public static class AuditLogSearchSql
{
    private const string LowercaseAccented =
        "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ";

    // Chỉ chữ và số người xem thấy: bỏ tên trường, đúng/sai và mã nội bộ (id, fundId...), nếu không "lan" khớp openingBalance
    private const string ShownValuesPath =
        """$.keyvalue() ? (!(@.key like_regex "(^i|I)d$")).value ? (@.type() == "string" || @.type() == "number")""";

    private static readonly string Accented = LowercaseAccented + LowercaseAccented.ToUpperInvariant();
    private static readonly StringTypeMapping TextMapping = new("text", System.Data.DbType.String);

    /// <summary>Các giá trị trước và sau của một dòng nhật ký.</summary>
    public static string ShownValues(string? oldValues, string? newValues) => throw OnlyInQueries();

    /// <summary>Tên người, bỏ dấu và viết thường.</summary>
    public static string Unaccented(string text) => throw OnlyInQueries();

    internal static void Register(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasDbFunction(typeof(AuditLogSearchSql).GetMethod(nameof(ShownValues))!)
            .HasTranslation(arguments => Normalized(Text("concat", [.. arguments.Select(ShownValuesOf)])));
        modelBuilder
            .HasDbFunction(typeof(AuditLogSearchSql).GetMethod(nameof(Unaccented))!)
            .HasTranslation(arguments => Normalized(arguments[0]));
    }

    private static SqlFunctionExpression ShownValuesOf(SqlExpression json) =>
        Text("jsonb_path_query_array", json, Constant(ShownValuesPath));

    // translate xoá ký tự không có chữ thay thế ở cùng vị trí: dấu chấm, dấu phẩy
    private static SqlFunctionExpression Normalized(SqlExpression text) =>
        Text("lower", Text("translate", text, Constant(Accented + ".,"), Constant(DiacriticsRemover.ToUnaccentedLowercase(Accented))));

    private static SqlFunctionExpression Text(string function, params SqlExpression[] arguments) =>
        new(function, arguments, nullable: true, arguments.Select(_ => false), typeof(string), TextMapping);

    private static SqlConstantExpression Constant(string value) => new(value, TextMapping);

    private static InvalidOperationException OnlyInQueries() => new("Chỉ dùng trong truy vấn EF.");
}
