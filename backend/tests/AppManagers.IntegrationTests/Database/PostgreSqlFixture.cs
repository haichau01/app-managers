using System.Security.Cryptography;
using DotNet.Testcontainers.Configurations;
using Testcontainers.PostgreSql;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Một container PostgreSQL riêng cho cả lần chạy test, tự xoá khi xong.
/// Không đọc chuỗi kết nối của máy, nên không thể chạm vào cơ sở dữ liệu thật (mục 10 thiết kế source base).
/// </summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    // Cùng image với compose.yml (mục 16.1: PostgreSQL 17), kể cả bản Debian
    public const string Image = "postgres:17-trixie";

    // Máy lập trình có thể cũng là máy bán hàng (mục 16.3): container test chỉ mở cho chính máy này
    private const string LocalhostOnly = "127.0.0.1";

    private readonly PostgreSqlContainer _container;

    static PostgreSqlFixture()
    {
        // Tắt Ryuk (container dọn dẹp của Testcontainers): nó mở cổng ra mọi địa chỉ mạng và có quyền
        // điều khiển Docker, nên máy khác trong Wi-Fi có thể bảo nó xoá container của bộ thật.
        // Fixture tự xoá container khi xong; nếu test bị dừng giữa chừng thì xoá tay container postgres còn sót.
        TestcontainersSettings.ResourceReaperEnabled = false;
    }

    public PostgreSqlFixture() =>
        _container = new PostgreSqlBuilder(Image)
            .WithPassword(Convert.ToHexString(RandomNumberGenerator.GetBytes(16)))
            // Mỗi lớp test có cơ sở dữ liệu và bể kết nối riêng, chạy song song trên cùng container: 100 kết nối mặc định không đủ
            .WithCommand("-c", "max_connections=500")
            .WithCreateParameterModifier(parameters =>
            {
                // PostgreSqlBuilder luôn mở cổng 5432 ra một cổng ngẫu nhiên của máy
                var portBindings = parameters.HostConfig?.PortBindings
                    ?? throw new InvalidOperationException("Container PostgreSQL test không có cổng nào được mở.");

                foreach (var binding in portBindings.Values.SelectMany(bindings => bindings))
                {
                    binding.HostIP = LocalhostOnly;
                }
            })
            .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
