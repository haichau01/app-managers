using AppManagers.Infrastructure.Persistence;
using CarWash.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Rental.Infrastructure;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Migration AddTrash (F54, PF24) đưa hàng hoá, phòng đã xoá mềm từ trước vào Thùng rác, giữ nguyên ngày xoá,
/// kéo theo hợp đồng, hoá đơn, phiếu của phòng đó; phòng và hàng còn dùng không đổi.
/// </summary>
public sealed class TrashMigrationTests(PostgreSqlFixture postgreSql) : IAsyncLifetime
{
    private const string MigrationBefore = "20270102083525_AddPropertyTrash";

    // Tên do test tự sinh, chỉ có chữ thường và số, nên ghép thẳng vào câu lệnh được
    private readonly string _name = $"trash_{Guid.NewGuid():N}";

    private string ConnectionString => new NpgsqlConnectionStringBuilder(postgreSql.ConnectionString) { Database = _name }.ToString();

    public async ValueTask InitializeAsync()
    {
        await using var serverConnection = new NpgsqlConnection(postgreSql.ConnectionString);
        await serverConnection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE {_name};", serverConnection);
        await create.ExecuteNonQueryAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task OldSoftDeletedItemsMoveToTheTrashAndTheOthersStay()
    {
        await MigrateToAsync(MigrationBefore);

        // Phòng 1, hàng 1 còn dùng; phòng 2, hàng 2 đã xoá 10 ngày trước
        await ExecuteAsync("""
            INSERT INTO users (id, username, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
            OVERRIDING SYSTEM VALUE VALUES (1, 'quanly1', 'Lan', 'hash', 'PROPERTY_MANAGER', 'ACTIVE', 0, now(), now());
            INSERT INTO categories (id, name, business_line, is_hidden, sort_order, created_at, updated_at)
            OVERRIDING SYSTEM VALUE VALUES (1, 'Nhớt', 'CAR_WASH', false, 1, now(), now());
            INSERT INTO products (id, code, name, unaccented_name, category_id, sale_price, cost_price, stock_quantity, status, allows_fractional_quantity,
                is_stock_tracked, requires_price_at_sale, created_at, updated_at, deleted_at)
            OVERRIDING SYSTEM VALUE
            SELECT n, 'SP' || n, 'Nhớt ' || n, 'nhot ' || n, 1, 1, 0, 0, 'ON_SALE', false, false, false, now(), now(),
                CASE n WHEN 2 THEN now() - interval '10 days' END
            FROM generate_series(1, 2) AS n;
            INSERT INTO rental.properties (id, code, name, electricity_price, water_pricing, water_price, created_at, updated_at)
            OVERRIDING SYSTEM VALUE VALUES (1, 'KA', 'Khu A', 0, 'PER_ROOM', 0, now(), now());
            INSERT INTO rental.rooms (id, property_id, code, rent, max_occupants, status, created_at, updated_at, deleted_at)
            OVERRIDING SYSTEM VALUE
            SELECT n, 1, '10' || n, 1, 1, 'VACANT', now(), now(), CASE n WHEN 2 THEN now() - interval '10 days' END FROM generate_series(1, 2) AS n;
            INSERT INTO rental.tenants (id, property_id, full_name, created_at, updated_at)
            OVERRIDING SYSTEM VALUE VALUES (1, 1, 'Mai', now(), now());
            INSERT INTO rental.leases (id, room_id, main_tenant_id, start_date, rent, deposit_amount, occupant_count, vehicle_count, status, idempotency_key, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, 1, '2026-11-01', 1, 0, 1, 0, 'ACTIVE', 'lease' || id, now(), now() FROM rental.rooms;
            INSERT INTO rental.meter_readings (id, room_id, lease_id, kind, read_on, electricity_reading, period, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, id, 'PERIODIC', '2026-11-30', 1, '2026-11-01', now(), now() FROM rental.rooms;
            INSERT INTO rental.bills (id, code, lease_id, period, meter_reading_id, total_amount, status, created_by_id, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, 'HD' || id, id, '2026-11-01', id, 1, 'ACTIVE', 1, now(), now() FROM rental.rooms;
            INSERT INTO rental.funds (id, property_id, name, kind, opening_balance, start_date, is_active, created_at, updated_at)
            OVERRIDING SYSTEM VALUE VALUES (1, 1, 'Tiền mặt', 'CASH', 0, '2026-11-01', true, now(), now());
            INSERT INTO rental.fund_entries (id, code, fund_id, direction, kind, lease_id, amount, occurred_at, description, status, idempotency_key, created_by_id, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, 'PT' || id, 1, 'IN', 'RENT_IN', id, 1, now(), 'Thu', 'ACTIVE', 'rent' || id, 1, now(), now() FROM rental.rooms;
            """);

        await MigrateToAsync(null);

        string[] tables = ["products", "rental.rooms", "rental.leases", "rental.bills", "rental.fund_entries"];
        foreach (var table in tables)
        {
            Assert.Equal((table, 2), (table, await ScalarAsync($"SELECT id FROM {table} WHERE trash_entry_id IS NOT NULL")));
            Assert.Equal((table, 1), (table, await ScalarAsync($"SELECT count(*) FROM {table} WHERE trash_entry_id IS NULL")));
        }

        // Hạn 30 ngày tính từ lúc đã xoá, không tính lại từ lúc cập nhật app
        const string TenDaysOld = "deleted_at < now() - interval '9 days'";
        Assert.Equal(1, await ScalarAsync($"SELECT count(*) FROM trash_entries WHERE kind = 'PRODUCT' AND entity_id = 2 AND {TenDaysOld}"));
        Assert.Equal(1, await ScalarAsync($"SELECT count(*) FROM rental.trash_entries WHERE kind = 'ROOM' AND name = '102' AND {TenDaysOld}"));
    }

    // D52: phiếu cũ từng chuyển giữa hai khu giữ nguyên tiền nhưng tách rời; phiếu chuyển trong một khu vẫn nối
    [Fact]
    public async Task OldTransfersBetweenPropertiesAreUnlinkedAndKeepTheirMoney()
    {
        await MigrateToAsync("20270102161540_AddUserTrash");

        // Phiếu 1–2 chuyển khu 1 sang 2, 3–4 cũng vậy nhưng đã xoá từ khu 1; 5–6 chuyển trong khu 1. Quỹ 3 là tài khoản của khu 1
        await ExecuteAsync("""
            INSERT INTO users (id, username, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
            OVERRIDING SYSTEM VALUE VALUES (1, 'quantri', 'Lan', 'hash', 'SUPER_ADMIN', 'ACTIVE', 0, now(), now());
            INSERT INTO rental.properties (id, code, name, electricity_price, water_pricing, water_price, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT n, 'K' || chr(64 + n), 'Khu', 0, 'PER_ROOM', 0, now(), now() FROM generate_series(1, 2) AS n;
            INSERT INTO rental.funds (id, property_id, name, kind, opening_balance, start_date, is_active, created_at, updated_at)
            OVERRIDING SYSTEM VALUE VALUES (1, 1, 'Tiền mặt', 'CASH', 0, '2026-11-01', true, now(), now()),
                (2, 2, 'Tiền mặt', 'CASH', 0, '2026-11-01', true, now(), now()), (3, 1, 'VCB', 'BANK_ACCOUNT', 0, '2026-11-01', true, now(), now());
            INSERT INTO rental.trash_entries (id, property_id, kind, entity_id, name, deleted_at, deleted_by_id, created_at, updated_at)
            OVERRIDING SYSTEM VALUE VALUES (50, 1, 'FUND_ENTRY', 3, 'P3', now() - interval '10 days', 1, now(), now());
            SELECT setval(pg_get_serial_sequence('rental.trash_entries', 'id'), 100);
            INSERT INTO rental.fund_entries (id, code, fund_id, direction, kind, amount, occurred_at, description, status, idempotency_key, trash_entry_id, created_by_id, created_at, updated_at)
            OVERRIDING SYSTEM VALUE
            SELECT n, 'P' || CASE WHEN n > 4 THEN 5 ELSE n END, CASE n % 2 WHEN 1 THEN 1 ELSE CASE n WHEN 6 THEN 3 ELSE 2 END END,
                CASE n % 2 WHEN 1 THEN 'OUT' ELSE 'IN' END, 'FUND_TRANSFER', 100, now(), 'Chuyển', 'ACTIVE',
                CASE n % 2 WHEN 1 THEN 'key' || n END, CASE WHEN n IN (3, 4) THEN 50 END, 1, now(), now()
            FROM generate_series(1, 6) AS n;
            UPDATE rental.fund_entries SET counterpart_entry_id = CASE id % 2 WHEN 1 THEN id + 1 ELSE id - 1 END;
            """);

        await MigrateToAsync(null);

        Assert.Equal(4, await ScalarAsync("SELECT count(*) FROM rental.fund_entries WHERE id <= 4 AND counterpart_entry_id IS NULL AND amount = 100"));
        Assert.Equal(2, await ScalarAsync("SELECT count(*) FROM rental.fund_entries WHERE id > 4 AND counterpart_entry_id IS NOT NULL"));
        Assert.Equal(50, await ScalarAsync("SELECT trash_entry_id FROM rental.fund_entries WHERE id = 3"));
        Assert.Equal(1, await ScalarAsync("""
            SELECT count(*) FROM rental.fund_entries AS entry JOIN rental.trash_entries AS own ON own.id = entry.trash_entry_id
            WHERE entry.id = 4 AND own.property_id = 2 AND own.entity_id = 4 AND own.name = 'P4' AND own.deleted_at < now() - interval '9 days'
            """));
        Assert.Equal(2, await ScalarAsync("SELECT count(*) FROM rental.fund_entries WHERE trash_entry_id IS NULL AND id <= 2"));
    }

    private async Task MigrateToAsync(string? migration)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options;
        await using var context = new AppDbContext(
            options,
            [
                new EntityConfigurationAssembly(typeof(CarWashInfrastructureSetup).Assembly),
                new EntityConfigurationAssembly(typeof(RentalInfrastructureSetup).Assembly),
            ]);
        await context.GetService<IMigrator>().MigrateAsync(migration, TestContext.Current.CancellationToken);
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }
}
