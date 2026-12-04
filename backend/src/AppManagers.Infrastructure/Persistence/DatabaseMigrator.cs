using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Chạy migration bằng tài khoản chủ cơ sở dữ liệu, rồi cấp cho tài khoản của app đúng quyền đọc ghi dữ liệu.
/// App không tạo, sửa, xoá bảng được, nên lộ mật khẩu của app cũng không xoá được cấu trúc (bước 3, review bước 2).
/// Chạy lại nhiều lần không sao: migration đã chạy thì bỏ qua, cấp quyền thì cấp lại như cũ.
/// </summary>
public static partial class DatabaseMigrator
{
    // Mục 9.3: nhat_ky và bien_dong_kho chỉ thêm, không sửa, không xoá
    private const string AppendOnlyTables = "audit_logs, stock_movements";

    public static async Task MigrateAsync(AppDbContext ownerContext, string appConnectionString, CancellationToken cancellationToken)
    {
        var appRole = new NpgsqlConnectionStringBuilder(appConnectionString).Username;
        if (appRole is null || !SafeRoleName().IsMatch(appRole))
        {
            throw new InvalidOperationException("Tên tài khoản trong ConnectionStrings:App chỉ được có chữ thường, số và dấu gạch dưới.");
        }

        await ownerContext.Database.MigrateAsync(cancellationToken);
        await ownerContext.Database.ExecuteSqlRawAsync(GrantDataAccessSql(appRole), cancellationToken);
    }

    // Tên tài khoản đã kiểm tra chỉ có chữ thường, số, gạch dưới nên ghép vào câu lệnh được
    private static string GrantDataAccessSql(string appRole) => $"""
        GRANT USAGE ON SCHEMA public TO "{appRole}";
        GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO "{appRole}";
        GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO "{appRole}";
        REVOKE UPDATE, DELETE ON {AppendOnlyTables} FROM "{appRole}";
        REVOKE ALL ON "__EFMigrationsHistory" FROM "{appRole}";
        """;

    [GeneratedRegex("^[a-z_][a-z0-9_]{0,62}$")]
    private static partial Regex SafeRoleName();
}
