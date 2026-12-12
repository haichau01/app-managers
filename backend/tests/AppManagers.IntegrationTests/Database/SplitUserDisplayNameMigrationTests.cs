using AppManagers.Infrastructure.Persistence;
using CarWash.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Rental.Infrastructure;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Migration SplitUserDisplayName (mục 9.3, 1.15) chép tên cũ sang họ và tên, không làm mất tên người dùng đã có.
/// Dùng cơ sở dữ liệu riêng, dừng ở migration trước để có cột display_name rồi mới chạy tiếp.
/// </summary>
public sealed class SplitUserDisplayNameMigrationTests(PostgreSqlFixture postgreSql) : IAsyncLifetime
{
    private const string MigrationBeforeSplit = "20261205052239_LowerCaseUsernames";

    // Tên do test tự sinh, chỉ có chữ thường và số, nên ghép thẳng vào câu lệnh được
    private readonly string _name = $"split_{Guid.NewGuid():N}";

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
    public async Task OldDisplayNameIsSplitIntoLastNameAndFirstName()
    {
        await MigrateToAsync(MigrationBeforeSplit);
        await ExecuteAsync("""
            INSERT INTO users (username, display_name, password_hash, role, status, failed_login_count, created_at, updated_at)
            VALUES ('ba.chu', '  Nguyễn Văn Lan ', 'hash', 'OWNER', 'ACTIVE', 0, now(), now()),
                   ('mot.chu', 'Lan', 'hash', 'CASHIER', 'ACTIVE', 0, now(), now()),
                   ('ten.trong', '   ', 'hash', 'CASHIER', 'ACTIVE', 0, now(), now());
            """);

        await MigrateToAsync(migration: null);

        Assert.Equal(("Nguyễn Văn", "Lan"), await ReadNamesAsync("ba.chu"));
        Assert.Equal(((string?)null, "Lan"), await ReadNamesAsync("mot.chu"));
        // Tên cũ trống thì lấy tên đăng nhập, vì tên mới là bắt buộc
        Assert.Equal(((string?)null, "ten.trong"), await ReadNamesAsync("ten.trong"));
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

    private async Task<(string? LastName, string FirstName)> ReadNamesAsync(string username)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT last_name, first_name FROM users WHERE username = @username", connection);
        command.Parameters.AddWithValue("username", username);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
        var lastName = await reader.IsDBNullAsync(0, TestContext.Current.CancellationToken) ? null : reader.GetString(0);
        return (lastName, reader.GetString(1));
    }
}
