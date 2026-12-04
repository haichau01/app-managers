using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Địa chỉ Caddy cấu hình sai thì app không khởi động, thay vì lặng lẽ không tin Caddy.
/// </summary>
public sealed class ReverseProxyOptionsTests
{
    [Fact]
    public void AppDoesNotStartWhenTrustedProxyIsNotAnIpAddress()
    {
        using var appFactory = new AppFactory();
        using var factory = appFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("ReverseProxy:TrustedProxies:0", "caddy"));

        var error = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("ReverseProxy:TrustedProxies", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AppStartsWithValidTrustedProxyAddress()
    {
        using var appFactory = new AppFactory();
        using var factory = appFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("ReverseProxy:TrustedProxies:0", "172.30.10.2"));

        using var client = factory.CreateClient();

        Assert.NotNull(client);
    }
}
