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
    private const string InvalidRoleNameMessage =
        "Tên tài khoản trong ConnectionStrings:App chỉ được có chữ thường, số, dấu gạch dưới, "
        + "không là \"public\" và không bắt đầu bằng \"pg_\".";

    public static async Task MigrateAsync(AppDbContext ownerContext, string appConnectionString, CancellationToken cancellationToken)
    {
        var appRole = new NpgsqlConnectionStringBuilder(appConnectionString).Username;
        if (appRole is null || !SafeRoleName().IsMatch(appRole))
        {
            throw new InvalidOperationException(InvalidRoleNameMessage);
        }

        await ownerContext.Database.MigrateAsync(cancellationToken);

        // Kiểm tra sau migration vì cần biết tài khoản có làm chủ bảng nào không
        await EnsureLeastPrivilegeAsync(ownerContext, appRole, cancellationToken);

        var appendOnlyTables = AppendOnlyTables.In(ownerContext.GetService<IDesignTimeModel>().Model);
        await ownerContext.Database.ExecuteSqlRawAsync(GrantDataAccessSql(appRole, appendOnlyTables), cancellationToken);
    }

    /// <summary>
    /// Chuỗi kết nối của app bị đặt nhầm (tài khoản chủ, tài khoản có quyền đặc biệt) thì dừng, không cấp quyền:
    /// nếu không, app chạy với toàn quyền mà không ai biết, và lệnh thu quyền có thể tự khoá tài khoản chủ.
    /// </summary>
    private static async Task EnsureLeastPrivilegeAsync(AppDbContext ownerContext, string appRole, CancellationToken cancellationToken)
    {
        var problem = await ownerContext.Database
            .SqlQuery<string>($"""
                SELECT CASE
                    WHEN role.oid IS NULL THEN 'chưa có tài khoản này; tạo bằng deploy/postgres/initdb/10-create-app-role.sh'
                    WHEN role.rolname = current_user THEN 'trùng tài khoản chủ của ConnectionStrings:Migration'
                    WHEN role.rolsuper OR role.rolcreaterole OR role.rolcreatedb OR role.rolreplication OR role.rolbypassrls
                        THEN 'tài khoản có quyền đặc biệt (superuser, tạo cơ sở dữ liệu, tạo tài khoản, replication hoặc bỏ qua RLS)'
                    WHEN EXISTS (SELECT 1 FROM pg_auth_members WHERE member = role.oid)
                        THEN 'tài khoản là thành viên của vai trò khác, nên có thêm quyền của vai trò đó'
                    WHEN EXISTS (SELECT 1 FROM pg_tables WHERE schemaname = 'public' AND tableowner = role.rolname)
                        THEN 'tài khoản là chủ của bảng'
                    ELSE ''
                END AS "Value"
                FROM (SELECT {appRole}::name AS requested_name) AS requested
                LEFT JOIN pg_roles AS role ON role.rolname = requested.requested_name
                """)
            .SingleAsync(cancellationToken);

        if (problem.Length > 0)
        {
            throw new InvalidOperationException($"Không cấp quyền cho tài khoản app \"{appRole}\": {problem}.");
        }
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

    // "public" là mọi tài khoản; vai trò "pg_..." là vai trò có sẵn của PostgreSQL
    [GeneratedRegex("^(?!pg_)(?!public$)[a-z_][a-z0-9_]{0,62}$")]
    private static partial Regex SafeRoleName();
}
