using Testcontainers.PostgreSql;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Một container PostgreSQL riêng cho cả lần chạy test, tự xoá khi xong.
/// Không đọc chuỗi kết nối của máy, nên không thể chạm vào cơ sở dữ liệu thật (mục 10 thiết kế source base).
/// </summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    // Cùng bản chính với compose.yml (mục 16.1: PostgreSQL 17)
    public const string Image = "postgres:17";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
