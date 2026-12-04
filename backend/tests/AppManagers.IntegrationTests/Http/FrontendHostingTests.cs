using System.Net;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// App phục vụ React đã build ở cùng địa chỉ với API (mục 16.1).
/// </summary>
public sealed class FrontendHostingTests(AppFactory factory) : IClassFixture<AppFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/orders/today")]
    [InlineData("/api-docs")]
    public async Task PageRouteReturnsReactIndexPage(string path)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(AppFactory.IndexHtmlContent, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task MissingFileReturnsNotFoundInsteadOfReactPage()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/assets/missing.js", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task IndexPageMustBeRevalidatedSoPhonesGetNewVersions()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.True(response.Headers.CacheControl?.NoCache);
    }

    [Fact]
    public async Task HashedAssetIsCachedForever()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(AppFactory.HashedAssetPath, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl?.MaxAge);
        Assert.Contains(response.Headers.CacheControl?.Extensions ?? [], extension => extension.Name == "immutable");
    }
}
