using AppManagers.Infrastructure.Persistence;
using CarWash.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Một cơ sở dữ liệu mới trong container test, đã chạy mọi migration. Mỗi lớp test dùng một cơ sở dữ liệu riêng
/// để không thấy dữ liệu của nhau. Container bị xoá khi chạy test xong, nên không cần xoá cơ sở dữ liệu.
/// </summary>
public sealed class MigratedDatabaseFixture(PostgreSqlFixture postgreSql) : IAsyncLifetime
{
    private readonly string _databaseName = $"migrated_{Guid.NewGuid():N}";

    public string ConnectionString => new NpgsqlConnectionStringBuilder(postgreSql.ConnectionString) { Database = _databaseName }.ToString();

    public async ValueTask InitializeAsync()
    {
        await using (var serverConnection = new NpgsqlConnection(postgreSql.ConnectionString))
        {
            await serverConnection.OpenAsync();
            // Tên do test tự sinh, chỉ có chữ thường và số
            await using var createDatabase = new NpgsqlCommand($"CREATE DATABASE {_databaseName}", serverConnection);
            await createDatabase.ExecuteNonQueryAsync();
        }

        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options;
        return new AppDbContext(options, [new EntityConfigurationAssembly(typeof(CarWashInfrastructureSetup).Assembly)]);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
