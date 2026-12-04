using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Lỗi chưa bắt trả 500 dạng ProblemDetails, không lộ nội dung lỗi, vẫn có header bảo mật.
/// </summary>
public sealed class ServerErrorTests : IAsyncLifetime
{
    private const string SecretErrorDetail = "chi tiết nội bộ không được lộ";

    private readonly AppFactory _appFactory = new();
    private HttpResponseMessage _response = null!;

    public async ValueTask InitializeAsync()
    {
        // Cho /api/health ném lỗi khi ghi kết quả, để có một lỗi chưa bắt mà không cần endpoint riêng cho test
        await using var factory = _appFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.Configure<HealthCheckOptions>(options =>
                    options.ResponseWriter = (_, _) => throw new InvalidOperationException(SecretErrorDetail))));
        using var client = factory.CreateClient();

        _response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), TestContext.Current.CancellationToken);
        await _response.Content.LoadIntoBufferAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _response.Dispose();
        await _appFactory.DisposeAsync();
    }

    [Fact]
    public async Task UnhandledErrorReturnsInternalErrorProblemWithoutDetails()
    {
        var body = await _response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var problem = JsonSerializer.Deserialize<JsonElement>(body);

        Assert.Equal(HttpStatusCode.InternalServerError, _response.StatusCode);
        Assert.Equal("INTERNAL_ERROR", problem.GetProperty("code").GetString());
        Assert.DoesNotContain(SecretErrorDetail, body, StringComparison.Ordinal);
    }

    [Fact]
    public void UnhandledErrorKeepsSecurityHeaders()
    {
        Assert.True(_response.Headers.Contains("X-Content-Type-Options"));
        Assert.True(_response.Headers.Contains("X-Frame-Options"));
        Assert.True(_response.Headers.Contains("Referrer-Policy"));
    }
}
