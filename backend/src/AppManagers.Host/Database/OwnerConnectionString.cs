using System.Data.Common;

namespace AppManagers.Host.Database;

/// <summary>Tài khoản chủ cơ sở dữ liệu, chỉ lệnh migrate và reset-test-data dùng; app chạy bằng tài khoản ít quyền.</summary>
internal static class OwnerConnectionString
{
    public const string Name = "Migration";

    private const string MissingMessage =
        "Lệnh migrate và reset-test-data cần chuỗi kết nối ConnectionStrings:Migration bằng tài khoản chủ cơ sở dữ liệu.";

    public static string Require(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(Name);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(MissingMessage);
        }

        return connectionString;
    }

    // Không có tên thì trả chuỗi rỗng; lệnh reset-test-data không cho xác nhận với tên rỗng
    public static string DatabaseNameOf(string connectionString) =>
        new DbConnectionStringBuilder { ConnectionString = connectionString }.TryGetValue("Database", out var name) && name is string text
            ? text
            : "";
}
