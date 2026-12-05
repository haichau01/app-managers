using Npgsql;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Dữ liệu mà lệnh init nạp (9.5) nhưng cơ sở dữ liệu của test chỉ có migration.</summary>
internal static class CarWashTestData
{
    /// <summary>Quỹ tiền mặt của mảng rửa xe; đã có thì thôi.</summary>
    public static async Task EnsureCashFundAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO funds (name, kind, opening_balance, start_date, is_default, is_active, business_line, created_at, updated_at)
            VALUES ('Tiền mặt', 'CASH', 0, current_date, false, true, 'CAR_WASH', now(), now())
            ON CONFLICT DO NOTHING
            """,
            connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
