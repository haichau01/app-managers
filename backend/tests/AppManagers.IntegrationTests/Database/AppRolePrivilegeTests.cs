using Npgsql;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Tài khoản của app chỉ đọc ghi dữ liệu: không đổi được cấu trúc, không sửa xoá được bảng chỉ thêm (mục 9.3).
/// Lộ mật khẩu của app thì kẻ xấu cũng không xoá được bảng hay nhật ký.
/// </summary>
public sealed class AppRolePrivilegeTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>
{
    private const string InsufficientPrivilege = "42501";

    private const string InsertAuditLog = """
        INSERT INTO audit_logs (actor_type, action, entity_type, entity_id, created_at)
        VALUES ('SYSTEM', 'TEST', 'products', 1, now())
        """;

    [Fact]
    public async Task AppCanReadAndWriteData()
    {
        await RunAsAppAsync($"""
            {InsertAuditLog};
            UPDATE counters SET last_value = last_value + 1 WHERE prefix = 'DH';
            INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at)
            VALUES ('Rửa xe', 1, false, 'CAR_WASH', now(), now());
            DELETE FROM categories;
            SELECT count(*) FROM users;
            """);
    }

    [Theory]
    [InlineData("UPDATE audit_logs SET action = 'CHANGED'")]
    [InlineData("DELETE FROM audit_logs")]
    [InlineData("UPDATE stock_movements SET quantity = 0")]
    [InlineData("DELETE FROM stock_movements")]
    public async Task AppCannotChangeAppendOnlyTables(string sql)
    {
        await AssertDeniedAsync($"{InsertAuditLog}; {sql}");
    }

    [Theory]
    [InlineData("CREATE TABLE stolen (id int)")]
    [InlineData("DROP TABLE orders")]
    [InlineData("ALTER TABLE orders ADD COLUMN note text")]
    [InlineData("TRUNCATE orders")]
    [InlineData("SELECT * FROM \"__EFMigrationsHistory\"")]
    public async Task AppCannotChangeStructure(string sql)
    {
        await AssertDeniedAsync(sql);
    }

    [Fact]
    public async Task MigratingAgainChangesNothing()
    {
        await database.MigrateAsync();

        await AssertDeniedAsync("DELETE FROM audit_logs");
    }

    private async Task AssertDeniedAsync(string sql)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() => RunAsAppAsync(sql));

        Assert.Equal(InsufficientPrivilege, exception.SqlState);
    }

    private async Task RunAsAppAsync(string sql)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new NpgsqlConnection(database.AppConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);

        await transaction.RollbackAsync(cancellationToken);
    }
}
