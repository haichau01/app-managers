using AppManagers.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AppManagers.IntegrationTests.Database;

/// <summary>Migration tạo đúng các bảng của mục 9.3 và khớp model hiện tại (mục 10 thiết kế source base).</summary>
public sealed class MigrationTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>
{
    // Mục 9.3 bo_dem: mỗi loại mã một dòng
    private static readonly string[] CodePrefixes = ["CQ", "DH", "HD", "KK", "NK", "PC", "PT", "SP", "TB", "TD", "TN"];

    [Fact]
    public void ModelHasNoChangesMissingFromMigrations()
    {
        using var context = database.CreateContext();

        // Đổi entity hay cấu hình mà quên tạo migration thì test này đỏ
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task MigrationsCreateEveryTableOfTheModel()
    {
        await using var context = database.CreateContext();
        var modelTables = context.Model.GetEntityTypes().Select(DatabaseTables.QualifiedName).Order(StringComparer.Ordinal);

        // Mọi schema của app, không chỉ public: bảng phòng trọ nằm ở schema rental
        var databaseTables = await QueryStringsAsync("""
            SELECT '"' || table_schema || '"."' || table_name || '"' FROM information_schema.tables
            WHERE table_schema NOT IN ('pg_catalog', 'information_schema') AND table_name <> '__EFMigrationsHistory'
            """);

        Assert.Equal(modelTables, databaseTables.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task MigrationsCreateOneCounterPerCodePrefixStartingAtZero()
    {
        var counters = await QueryStringsAsync("SELECT prefix || ':' || last_value FROM counters ORDER BY prefix");

        Assert.Equal(CodePrefixes.Select(prefix => $"{prefix}:0"), counters);
    }

    private async Task<List<string>> QueryStringsAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        var values = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }
}
