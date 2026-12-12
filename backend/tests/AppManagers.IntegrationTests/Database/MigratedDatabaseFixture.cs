using System.Security.Cryptography;
using AppManagers.Infrastructure.Persistence;
using CarWash.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rental.Infrastructure;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Một cơ sở dữ liệu mới trong container test, đã chạy migration như lệnh migrate: bằng tài khoản chủ,
/// rồi cấp quyền cho một tài khoản app riêng. Mỗi lớp test dùng cơ sở dữ liệu và tài khoản riêng.
/// Container bị xoá khi chạy test xong, nên không cần xoá cơ sở dữ liệu.
/// </summary>
public sealed class MigratedDatabaseFixture(PostgreSqlFixture postgreSql) : IAsyncLifetime
{
    // Tên do test tự sinh, chỉ có chữ thường và số, nên ghép thẳng vào câu lệnh được
    private readonly string _name = $"migrated_{Guid.NewGuid():N}";
    private readonly string _appPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    /// <summary>Tài khoản chủ, như ConnectionStrings:Migration.</summary>
    public string ConnectionString => new NpgsqlConnectionStringBuilder(postgreSql.ConnectionString) { Database = _name }.ToString();

    /// <summary>Tài khoản ít quyền của app, như ConnectionStrings:App.</summary>
    public string AppConnectionString => new NpgsqlConnectionStringBuilder(ConnectionString)
    {
        Username = AppRole,
        Password = _appPassword,
    }.ToString();

    private string AppRole => $"{_name}_app";

    public async ValueTask InitializeAsync()
    {
        await using (var serverConnection = new NpgsqlConnection(postgreSql.ConnectionString))
        {
            await serverConnection.OpenAsync();
            // Như deploy/postgres/initdb/10-create-app-role.sh: tài khoản đăng nhập được, không có quyền gì khác
            await using var create = new NpgsqlCommand(
                $"CREATE DATABASE {_name}; CREATE ROLE {AppRole} LOGIN PASSWORD '{_appPassword}';",
                serverConnection);
            await create.ExecuteNonQueryAsync();
        }

        await MigrateAsync();
    }

    public async Task MigrateAsync()
    {
        await using var context = CreateContext();
        await DatabaseMigrator.MigrateAsync(context, AppConnectionString, CancellationToken.None);
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options;
        return new AppDbContext(
            options,
            [
                new EntityConfigurationAssembly(typeof(CarWashInfrastructureSetup).Assembly),
                new EntityConfigurationAssembly(typeof(RentalInfrastructureSetup).Assembly),
            ]);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
