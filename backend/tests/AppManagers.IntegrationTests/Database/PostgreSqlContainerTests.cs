using Npgsql;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Kiểm tra máy chạy được PostgreSQL thật cho test transaction và khoá dòng (docs/code-conventions.md, "Khi thay đổi").
/// </summary>
public sealed class PostgreSqlContainerTests(PostgreSqlFixture database)
{
    private const string ExpectedMajorVersion = "17.";

    [Fact]
    public async Task ContainerRunsPostgreSql17()
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = new NpgsqlCommand("SHOW server_version", connection);
        var version = (string?)await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);

        Assert.StartsWith(ExpectedMajorVersion, version, StringComparison.Ordinal);
    }
}
