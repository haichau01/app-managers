using AppManagers.Infrastructure.Persistence;
using CarWash.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Rental.Infrastructure;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Migration DeletePropertiesCompletely (PF25) xoá hẳn nhà trọ đã xoá mềm, không đụng tới nhà trọ còn dùng.
/// Dùng cơ sở dữ liệu riêng, dừng ở migration trước để có cột deleted_at rồi mới chạy tiếp.
/// </summary>
public sealed class DeletePropertiesCompletelyMigrationTests(PostgreSqlFixture postgreSql) : IAsyncLifetime
{
    private const string MigrationBefore = "20270102053502_AddRentalDeletion";

    // Tên do test tự sinh, chỉ có chữ thường và số, nên ghép thẳng vào câu lệnh được
    private readonly string _name = $"purge_{Guid.NewGuid():N}";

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
    public async Task SoftDeletedPropertyIsPurgedAndTheOtherKeepsEverything()
    {
        await MigrateToAsync(MigrationBefore);

        // Nhà trọ 1 còn dùng, nhà trọ 2 đã xoá mềm; mỗi nhà một dòng ở mọi bảng. Phiếu 1 nhà này chuyển quỹ cho phiếu 2 nhà kia
        await ExecuteAsync("""
            INSERT INTO users (id, username, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
            OVERRIDING SYSTEM VALUE
            SELECT n, 'quanly' || n, 'Lan', 'hash', 'PROPERTY_MANAGER', 'ACTIVE', 0, now(), now() FROM generate_series(1, 2) AS n;
            INSERT INTO rental.properties (id, code, name, electricity_price, water_pricing, water_price, created_at, updated_at, deleted_at)
            OVERRIDING SYSTEM VALUE
            SELECT n, 'K' || chr(64 + n), 'Khu', 0, 'PER_ROOM', 0, now(), now(), CASE n WHEN 2 THEN now() END FROM generate_series(1, 2) AS n;
            INSERT INTO rental.property_managers (user_id, property_id, created_at, updated_at) SELECT id, id, now(), now() FROM rental.properties;
            INSERT INTO rental.rooms (id, property_id, code, rent, max_occupants, status, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, '101', 1, 1, 'OCCUPIED', now(), now() FROM rental.properties;
            INSERT INTO rental.service_fees (id, property_id, name, basis, unit_price, is_active, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, 'Rác', 'PER_ROOM', 1, true, now(), now() FROM rental.properties;
            INSERT INTO rental.tenants (id, property_id, full_name, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, 'Mai', now(), now() FROM rental.properties;
            INSERT INTO rental.tenant_documents (tenant_id, side, content, content_type, created_at, updated_at)
            SELECT id, 'FRONT', '\xFFD8FF', 'image/jpeg', now(), now() FROM rental.properties;
            INSERT INTO rental.leases (id, room_id, main_tenant_id, start_date, rent, deposit_amount, occupant_count, vehicle_count, status, idempotency_key, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, id, '2026-11-01', 1, 0, 1, 0, 'ACTIVE', 'lease' || id, now(), now() FROM rental.properties;
            INSERT INTO rental.lease_occupants (lease_id, tenant_id, created_at) SELECT id, id, now() FROM rental.properties;
            INSERT INTO rental.lease_service_fees (lease_id, service_fee_id, created_at) SELECT id, id, now() FROM rental.properties;
            INSERT INTO rental.meter_readings (id, room_id, lease_id, kind, read_on, electricity_reading, period, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, id, 'PERIODIC', '2026-11-30', 1, '2026-11-01', now(), now() FROM rental.properties;
            INSERT INTO rental.bills (id, code, lease_id, period, meter_reading_id, total_amount, status, created_by_id, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, 'HD' || id, id, '2026-11-01', id, 1, 'ACTIVE', 1, now(), now() FROM rental.properties;
            INSERT INTO rental.bill_lines (bill_id, kind, description, line_amount, created_at)
            SELECT id, 'ADDITION', 'Khác', 1, now() FROM rental.properties;
            INSERT INTO rental.deposit_deductions (id, lease_id, amount, status, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, 1, 'ACTIVE', now(), now() FROM rental.properties;
            INSERT INTO rental.bill_allocations (bill_id, deposit_deduction_id, amount, created_at) SELECT id, id, 1, now() FROM rental.properties;
            INSERT INTO rental.funds (id, property_id, name, kind, opening_balance, start_date, is_active, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, id, 'Tiền mặt', 'CASH', 0, '2026-11-01', true, now(), now() FROM rental.properties;
            INSERT INTO rental.fund_entries (id, code, fund_id, direction, kind, amount, occurred_at, description, status, created_by_id, created_at, updated_at)
            OVERRIDING SYSTEM VALUE SELECT id, 'CQ' || id, id, 'IN', 'FUND_TRANSFER', 1, now(), 'Chuyển', 'ACTIVE', 1, now(), now() FROM rental.properties;
            UPDATE rental.fund_entries SET counterpart_entry_id = 3 - id;
            INSERT INTO rental.audit_logs (property_id, user_id, action, entity_type, entity_id, created_at)
            SELECT id, 1, 'CREATE_PROPERTY', 'properties', id, now() FROM rental.properties;
            """);

        await MigrateToAsync("20270102075836_DeletePropertiesCompletely");

        string[] tables =
        [
            "properties", "property_managers", "rooms", "service_fees", "tenants", "tenant_documents", "leases", "lease_occupants",
            "lease_service_fees", "meter_readings", "bills", "bill_lines", "bill_allocations", "deposit_deductions", "funds", "fund_entries",
        ];
        foreach (var table in tables)
        {
            Assert.Equal((table, 1), (table, await ScalarAsync($"SELECT count(*) FROM rental.{table}")));
        }

        Assert.Equal(1, await ScalarAsync("SELECT id FROM rental.properties"));
        Assert.Equal(1, await ScalarAsync("SELECT count(*) FROM rental.fund_entries WHERE id = 1 AND counterpart_entry_id IS NULL AND amount = 1"));
        Assert.Equal(2, await ScalarAsync("SELECT count(*) FROM rental.audit_logs"));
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
