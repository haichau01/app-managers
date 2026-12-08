using AppManagers.IntegrationTests.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.ReverseProxy;

/// <summary>
/// App chỉ tin X-Forwarded-* từ đúng địa chỉ Caddy (mục 6 thiết kế source base),
/// nếu không máy nào trong Wi-Fi cũng giả được https và địa chỉ người gửi.
/// </summary>
public sealed class ForwardedHeadersTests
{
    private const string CaddyAddress = "172.30.10.2";
    private const string OtherDeviceAddress = "192.168.1.50";
    private const string FakeClientAddress = "1.2.3.4";

    [Fact]
    public async Task HeadersFromCaddyAreUsed()
    {
        var response = await SendForwardedRequest(trustedProxy: CaddyAddress, sender: CaddyAddress);

        Assert.Equal("https", HeaderValue(response, ForwardedRequestProbe.SeenSchemeHeader));
        Assert.Equal(FakeClientAddress, HeaderValue(response, ForwardedRequestProbe.SeenRemoteIpHeader));
    }

    [Fact]
    public async Task HeadersFromOtherDeviceAreIgnored()
    {
        var response = await SendForwardedRequest(trustedProxy: CaddyAddress, sender: OtherDeviceAddress);

        Assert.Equal("http", HeaderValue(response, ForwardedRequestProbe.SeenSchemeHeader));
        Assert.Equal(OtherDeviceAddress, HeaderValue(response, ForwardedRequestProbe.SeenRemoteIpHeader));
    }

    [Fact]
    public async Task HeadersFromTrustedNetworkAreUsed()
    {
        var response = await SendForwardedRequest("ReverseProxy:TrustedNetworks:0", "10.0.0.0/8", sender: "10.214.3.7");

        Assert.Equal("https", HeaderValue(response, ForwardedRequestProbe.SeenSchemeHeader));
        Assert.Equal(FakeClientAddress, HeaderValue(response, ForwardedRequestProbe.SeenRemoteIpHeader));
    }

    [Fact]
    public async Task HeadersFromOutsideTrustedNetworkAreIgnored()
    {
        var response = await SendForwardedRequest("ReverseProxy:TrustedNetworks:0", "10.0.0.0/8", sender: OtherDeviceAddress);

        Assert.Equal("http", HeaderValue(response, ForwardedRequestProbe.SeenSchemeHeader));
        Assert.Equal(OtherDeviceAddress, HeaderValue(response, ForwardedRequestProbe.SeenRemoteIpHeader));
    }

    [Fact]
    public async Task HeadersAreIgnoredWhenNoProxyIsConfigured()
    {
        var response = await SendForwardedRequest(trustedProxy: null, sender: OtherDeviceAddress);

        Assert.Equal("http", HeaderValue(response, ForwardedRequestProbe.SeenSchemeHeader));
        Assert.Equal(OtherDeviceAddress, HeaderValue(response, ForwardedRequestProbe.SeenRemoteIpHeader));
    }

    private static Task<HttpResponseMessage> SendForwardedRequest(string? trustedProxy, string sender) =>
        SendForwardedRequest(trustedProxy is null ? null : "ReverseProxy:TrustedProxies:0", trustedProxy, sender);

    private static async Task<HttpResponseMessage> SendForwardedRequest(string? settingName, string? trusted, string sender)
    {
        await using var appFactory = new AppFactory();
        await using var factory = appFactory.WithWebHostBuilder(builder =>
        {
            if (settingName is not null)
            {
                builder.UseSetting(settingName, trusted);
            }

            builder.ConfigureTestServices(services => services.AddTransient<IStartupFilter, ForwardedRequestProbe>());
        });
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/health", UriKind.Relative));
        request.Headers.Add(ForwardedRequestProbe.RemoteIpHeader, sender);
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", FakeClientAddress);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static string? HeaderValue(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.Single() : null;
}
