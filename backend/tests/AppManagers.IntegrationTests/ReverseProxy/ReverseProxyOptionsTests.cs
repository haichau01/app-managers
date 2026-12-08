using AppManagers.IntegrationTests.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace AppManagers.IntegrationTests.ReverseProxy;

/// <summary>
/// Địa chỉ Caddy cấu hình sai thì app không khởi động, thay vì lặng lẽ không tin Caddy hoặc tin nhầm máy khác.
/// App có tin đúng địa chỉ hay không: xem ForwardedHeadersTests.
/// </summary>
public sealed class ReverseProxyOptionsTests
{
    [Theory]
    [InlineData("caddy")]
    // IPAddress.TryParse nhận chuỗi này thành 172.30.0.10
    [InlineData("172.30.10")]
    public void AppDoesNotStartWhenTrustedProxyIsNotAFullIpAddress(string address)
    {
        using var appFactory = new AppFactory();
        using var factory = appFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("ReverseProxy:TrustedProxies:0", address));

        var error = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("ReverseProxy:TrustedProxies", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("10.0.0.0")]
    // Còn bit máy sau dải: dễ là gõ nhầm
    [InlineData("10.1.2.3/8")]
    public void AppDoesNotStartWhenTrustedNetworkIsNotAFullNetwork(string network)
    {
        using var appFactory = new AppFactory();
        using var factory = appFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("ReverseProxy:TrustedNetworks:0", network));

        var error = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("ReverseProxy:TrustedNetworks", error.Message, StringComparison.Ordinal);
    }
}
