using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Bộ thật không khởi động khi AllowedHosts chưa ghi đúng địa chỉ (mục 16.3).
/// </summary>
public sealed class AllowedHostsGuardTests
{
    [Theory]
    [InlineData("*")]
    [InlineData("localhost;*")]
    [InlineData("")]
    public async Task ProductionRefusesToStartWhenAnyHostIsAllowed(string allowedHosts)
    {
        await using var app = ProductionApp(allowedHosts);

        var startup = () => app.CreateClient();

        var error = Assert.Throws<InvalidOperationException>(startup);
        Assert.Contains("AllowedHosts", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProductionStartsWhenOnlyTheShopAddressIsAllowed()
    {
        await using var app = ProductionApp("localhost;192.168.1.10");
        using var client = app.CreateClient();

        var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static WebApplicationFactory<Program> ProductionApp(string allowedHosts) =>
        new AppFactory().WithWebHostBuilder(builder =>
            builder
                .UseEnvironment("Production")
                .UseSetting("AllowedHosts", allowedHosts));
}
