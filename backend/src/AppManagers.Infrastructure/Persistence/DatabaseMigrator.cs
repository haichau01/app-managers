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

        var model = ownerContext.GetService<IDesignTimeModel>().Model;
        var schemas = SchemasOf(model);

        // Kiểm tra sau migration vì cần biết tài khoản có làm chủ bảng nào không
        await EnsureLeastPrivilegeAsync(ownerContext, appRole, schemas, cancellationToken);

        await ownerContext.Database.ExecuteSqlRawAsync(
            GrantDataAccessSql(appRole, schemas, AppendOnlyTables.In(model)), cancellationToken);
    }

    // Mỗi module có thể có schema riêng (phòng trọ: rental); bảng lịch sử migration luôn ở public
    private static string[] SchemasOf(IModel model) =>
        [.. model.GetEntityTypes().Select(DatabaseTables.SchemaOf).Append(DatabaseTables.DefaultSchema).Distinct().Order()];

    /// <summary>
    /// Chuỗi kết nối của app bị đặt nhầm (tài khoản chủ, tài khoản có quyền đặc biệt) thì dừng, không cấp quyền:
    /// nếu không, app chạy với toàn quyền mà không ai biết, và lệnh thu quyền có thể tự khoá tài khoản chủ.
    /// </summary>
    private static async Task EnsureLeastPrivilegeAsync(
        AppDbContext ownerContext, string appRole, string[] schemas, CancellationToken cancellationToken)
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
                    WHEN EXISTS (SELECT 1 FROM pg_tables WHERE schemaname = ANY({schemas}) AND tableowner = role.rolname)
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

    // Tên tài khoản đã kiểm tra chỉ có chữ thường, số, gạch dưới; tên schema, bảng lấy từ model EF. Nên ghép vào câu lệnh được
    private static string GrantDataAccessSql(string appRole, string[] schemas, IReadOnlyList<string> appendOnlyTables)
    {
        var revokeAppendOnly = appendOnlyTables.Count == 0
            ? string.Empty
            : $"REVOKE UPDATE, DELETE ON {string.Join(", ", appendOnlyTables)} FROM \"{appRole}\";";

        return string.Concat(schemas.Select(schema => GrantSchemaSql(appRole, schema))) + $"""
            {revokeAppendOnly}
            REVOKE ALL ON "{DatabaseTables.DefaultSchema}"."__EFMigrationsHistory" FROM "{appRole}";
            """;
    }

    // Quyền mặc định: bảng do migration sau tạo đã có quyền ngay, kể cả khi lần migrate đó lỗi trước bước cấp quyền.
    // Bảng chỉ thêm vẫn được thu quyền sửa, xoá ở cuối mỗi lần migrate.
    // UPDATE trên sequence: nạp bản sao lưu xong phải đặt lại số thứ tự tự tăng (mục 16.5)
    private static string GrantSchemaSql(string appRole, string schema) => $"""
        GRANT USAGE ON SCHEMA "{schema}" TO "{appRole}";
        GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA "{schema}" TO "{appRole}";
        GRANT USAGE, SELECT, UPDATE ON ALL SEQUENCES IN SCHEMA "{schema}" TO "{appRole}";
        ALTER DEFAULT PRIVILEGES IN SCHEMA "{schema}" GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO "{appRole}";
        ALTER DEFAULT PRIVILEGES IN SCHEMA "{schema}" GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO "{appRole}";

        """;

    // "public" là mọi tài khoản; vai trò "pg_..." là vai trò có sẵn của PostgreSQL
    [GeneratedRegex("^(?!pg_)(?!public$)[a-z_][a-z0-9_]{0,62}$")]
    private static partial Regex SafeRoleName();
}
