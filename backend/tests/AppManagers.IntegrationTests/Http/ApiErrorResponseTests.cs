using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Lỗi của API luôn là ProblemDetails có "code" (mục 6 thiết kế source base), kể cả khi app phục vụ React.
/// </summary>
public sealed class ApiErrorResponseTests(AppFactory factory) : IClassFixture<AppFactory>
{
    private const string ProblemJson = "application/problem+json";

    [Fact]
    public async Task HealthEndpointReportsHealthy()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("/api/not-here")]
    [InlineData("/api/car-wash/not-here")]
    [InlineData("/api")]
    [InlineData("/API/not-here")]
    public async Task UnknownApiPathReturnsNotFoundProblem(string path)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("NOT_FOUND", await ReadErrorCode(response));
    }

    [Fact]
    public async Task WrongMethodOnExistingApiReturnsMethodNotAllowedProblem()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsync(new Uri("/api/health", UriKind.Relative), content: null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("METHOD_NOT_ALLOWED", await ReadErrorCode(response));
    }

    private static async Task<string?> ReadErrorCode(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return body.GetProperty("code").GetString();
    }
}
