using AppManagers.Infrastructure.Persistence;
using Npgsql;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Lệnh migrate chỉ cấp quyền cho một tài khoản app thật sự ít quyền. Chuỗi kết nối của app bị đặt nhầm
/// (tài khoản chủ, "public", vai trò có sẵn của PostgreSQL) thì dừng và báo, không lặng lẽ cấp quyền sai.
/// </summary>
public sealed class DatabaseMigratorTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>
{
    [Theory]
    // Tài khoản chủ trong container test: app sẽ chạy với quyền xoá bảng, và lệnh thu quyền tự khoá chủ
    [InlineData("postgres")]
    // "public" là mọi tài khoản: cấp cho nó là cấp cho tất cả
    [InlineData("public")]
    // Vai trò có sẵn của PostgreSQL: mọi thành viên của nó sẽ nhận quyền đọc ghi
    [InlineData("pg_monitor")]
    // Chưa tạo tài khoản
    [InlineData("missing_app_role")]
    public async Task MigrateRejectsAppRoleThatIsNotALeastPrivilegeAccount(string appRole)
    {
        await using var context = database.CreateContext();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => DatabaseMigrator.MigrateAsync(context, AppConnectionStringFor(appRole), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task MigrateRejectsAppRoleThatCanCreateDatabases()
    {
        var appRole = $"creator_{Guid.NewGuid():N}";
        await ExecuteAsOwnerAsync($"CREATE ROLE {appRole} LOGIN CREATEDB");
        await using var context = database.CreateContext();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => DatabaseMigrator.MigrateAsync(context, AppConnectionStringFor(appRole), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task MigrateRejectsAppRoleThatBelongsToAnotherRole()
    {
        var appRole = $"member_{Guid.NewGuid():N}";
        await ExecuteAsOwnerAsync($"CREATE ROLE {appRole} LOGIN IN ROLE pg_read_all_data");
        await using var context = database.CreateContext();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => DatabaseMigrator.MigrateAsync(context, AppConnectionStringFor(appRole), TestContext.Current.CancellationToken));
    }

    private string AppConnectionStringFor(string appRole) =>
        new NpgsqlConnectionStringBuilder(database.AppConnectionString) { Username = appRole }.ToString();

    private async Task ExecuteAsOwnerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
