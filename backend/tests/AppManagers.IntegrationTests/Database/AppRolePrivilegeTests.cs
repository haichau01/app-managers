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

    private const string InsertRentalAuditLog = """
        INSERT INTO users (username, last_name, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
        VALUES ('manager', 'Quản', 'Lý', 'hash', 'PROPERTY_MANAGER', 'ACTIVE', 0, now(), now());
        INSERT INTO rental.properties (code, name, electricity_price, water_pricing, water_price, created_at, updated_at)
        VALUES ('KA', 'Khu A', 3500, 'PER_ROOM', 50000, now(), now());
        INSERT INTO rental.audit_logs (property_id, user_id, action, entity_type, entity_id, created_at)
        VALUES ((SELECT id FROM rental.properties), (SELECT id FROM users), 'TEST', 'properties', 1, now())
        """;

    private const string InsertStockMovementWithSources = """
        INSERT INTO users (username, last_name, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
        VALUES ('owner', 'Chủ', 'Tiệm', 'hash', 'OWNER', 'ACTIVE', 0, now(), now());
        INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at)
        VALUES ('Phụ kiện', 1, false, 'CAR_WASH', now(), now());
        INSERT INTO products (code, category_id, name, unaccented_name, sale_price, allows_fractional_quantity,
            requires_price_at_sale, is_stock_tracked, stock_quantity, cost_price, status, created_at, updated_at)
        VALUES ('SP000001', (SELECT id FROM categories), 'Nước rửa', 'nuoc rua', 30000, false,
            false, false, 0, 0, 'ON_SALE', now(), now());
        INSERT INTO stock_documents (code, kind, total_amount, status, created_by_id, idempotency_key, created_at, updated_at)
        VALUES ('TD000001', 'OPENING', 0, 'ACTIVE', (SELECT id FROM users), 'key-1', now(), now());
        INSERT INTO stock_movements (product_id, kind, quantity, unit_cost_price, stock_quantity_after, cost_price_after,
            stock_document_id, created_at)
        VALUES ((SELECT id FROM products), 'OPENING', 5, 0, 5, 0, (SELECT id FROM stock_documents), now())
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

    // Schema rental được cấp quyền riêng (L1): app ghi được, nhưng nhật ký vẫn chỉ thêm
    [Fact]
    public async Task AppCanWriteRentalData()
    {
        await RunAsAppAsync($"{InsertRentalAuditLog}; UPDATE rental.properties SET name = 'Khu B'; SELECT count(*) FROM rental.audit_logs");
    }

    [Theory]
    [InlineData("UPDATE rental.audit_logs SET action = 'CHANGED'")]
    [InlineData("DELETE FROM rental.audit_logs")]
    public async Task AppCannotChangeRentalAuditLog(string sql)
    {
        await AssertDeniedAsync($"{InsertRentalAuditLog}; {sql}");
    }

    [Theory]
    [InlineData("CREATE TABLE stolen (id int)")]
    [InlineData("DROP TABLE orders")]
    [InlineData("ALTER TABLE orders ADD COLUMN note text")]
    [InlineData("TRUNCATE orders")]
    public async Task AppCannotChangeStructure(string sql)
    {
        await AssertDeniedAsync(sql);
    }

    [Fact]
    public async Task AppCannotReadMigrationHistory()
    {
        await AssertDeniedAsync("SELECT * FROM \"__EFMigrationsHistory\"");
    }

    // Ghi biến động kho là việc hằng ngày; thu quyền sửa, xoá không được làm mất quyền thêm
    [Fact]
    public async Task AppCanAddToAppendOnlyTables()
    {
        await RunAsAppAsync($"""
            {InsertAuditLog};
            {InsertStockMovementWithSources};
            """);
    }

    // Khoá dòng khi ghi đơn, thanh toán, kho (mục 2 file đề xuất cấu trúc) cần quyền UPDATE trên bảng bị khoá
    [Theory]
    [InlineData("SELECT id FROM orders FOR UPDATE")]
    [InlineData("SELECT id FROM customers FOR UPDATE")]
    [InlineData("SELECT id FROM products FOR NO KEY UPDATE")]
    [InlineData("SELECT id FROM counters WHERE prefix = 'HD' FOR UPDATE")]
    [InlineData("SELECT pg_advisory_xact_lock(1, 2)")]
    public async Task AppCanLockRows(string sql)
    {
        await RunAsAppAsync(sql);
    }

    [Fact]
    public async Task MigratingAgainKeepsAppendOnlyRestriction()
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
