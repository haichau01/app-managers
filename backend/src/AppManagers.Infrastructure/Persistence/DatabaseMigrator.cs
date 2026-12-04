using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Chạy migration bằng tài khoản chủ cơ sở dữ liệu, rồi cấp cho tài khoản của app đúng quyền đọc ghi dữ liệu.
/// App không tạo, sửa, xoá bảng được, nên lộ mật khẩu của app cũng không xoá được cấu trúc (bước 3, review bước 2).
/// Chạy lại nhiều lần không sao: migration đã chạy thì bỏ qua, cấp quyền thì cấp lại như cũ.
/// </summary>
public static partial class DatabaseMigrator
{
    public static async Task MigrateAsync(AppDbContext ownerContext, string appConnectionString, CancellationToken cancellationToken)
    {
        var appRole = new NpgsqlConnectionStringBuilder(appConnectionString).Username;
        if (appRole is null || !SafeRoleName().IsMatch(appRole))
        {
            throw new InvalidOperationException("Tên tài khoản trong ConnectionStrings:App chỉ được có chữ thường, số và dấu gạch dưới.");
        }

        await ownerContext.Database.MigrateAsync(cancellationToken);

        var appendOnlyTables = AppendOnlyTables.In(ownerContext.GetService<IDesignTimeModel>().Model);
        await ownerContext.Database.ExecuteSqlRawAsync(GrantDataAccessSql(appRole, appendOnlyTables), cancellationToken);
    }

    // Tên tài khoản đã kiểm tra chỉ có chữ thường, số, gạch dưới; tên bảng lấy từ model EF. Nên ghép vào câu lệnh được
    private static string GrantDataAccessSql(string appRole, IReadOnlyList<string> appendOnlyTables)
    {
        var revokeAppendOnly = appendOnlyTables.Count == 0
            ? string.Empty
            : $"REVOKE UPDATE, DELETE ON {string.Join(", ", appendOnlyTables)} FROM \"{appRole}\";";

        return $"""
            GRANT USAGE ON SCHEMA public TO "{appRole}";
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO "{appRole}";
            GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO "{appRole}";
            {revokeAppendOnly}
            REVOKE ALL ON "__EFMigrationsHistory" FROM "{appRole}";
            """;
    }

    [GeneratedRegex("^[a-z_][a-z0-9_]{0,62}$")]
    private static partial Regex SafeRoleName();
}
