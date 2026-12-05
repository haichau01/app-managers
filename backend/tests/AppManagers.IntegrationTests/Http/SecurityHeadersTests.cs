namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Header bảo mật có ở cả trang React, API và lỗi API.
/// </summary>
public sealed class SecurityHeadersTests(AppFactory factory) : IClassFixture<AppFactory>
{
    public static TheoryData<string> Paths => ["/", "/api/health", "/api/not-here"];

    [Theory]
    [MemberData(nameof(Paths))]
    public async Task ResponseHasSecurityHeaders(string path)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal("nosniff", HeaderValue(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", HeaderValue(response, "X-Frame-Options"));
        Assert.Equal("same-origin", HeaderValue(response, "Referrer-Policy"));
        Assert.Equal("same-origin", HeaderValue(response, "Cross-Origin-Opener-Policy"));
        Assert.Equal("camera=(), microphone=(), geolocation=(), payment=()", HeaderValue(response, "Permissions-Policy"));
        Assert.StartsWith("default-src 'self'; script-src 'self';", HeaderValue(response, "Content-Security-Policy"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ApiResponseIsNotStoredByTheBrowser()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/not-here", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    private static string? HeaderValue(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.Single() : null;
}
