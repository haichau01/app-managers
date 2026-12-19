using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Gọi API như trình duyệt: qua HTTPS (cookie Secure), yêu cầu ghi có Origin của chính trang, giữ cookie phiên giữa các lần gọi.
/// </summary>
internal sealed class ApiTestClient : IDisposable
{
    private static readonly Uri SiteAddress = new("https://localhost");

    private readonly HttpClient _client;

    public ApiTestClient(WebApplicationFactory<Program> app) =>
        _client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SiteAddress });

    public async Task<HttpResponseMessage> LoginAsync(string username)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            "/api/auth/login",
            new { username, password = AuthTestServices.Password, installationId = AuthTestServices.NewInstallationId() });
        response.EnsureSuccessStatusCode();
        return response;
    }

    public Task<HttpResponseMessage> GetAsync(string path) =>
        _client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

    public async Task<JsonElement> GetJsonAsync(string path)
    {
        var response = await GetAsync(path);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        request.Headers.Add("Origin", SiteAddress.GetLeftPart(UriPartial.Authority));
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>Gửi nguyên nội dung file, như app gửi ảnh CCCD.</summary>
    public async Task<HttpResponseMessage> SendBytesAsync(HttpMethod method, string path, byte[] content)
    {
        using var request = new HttpRequestMessage(method, path) { Content = new ByteArrayContent(content) };
        request.Headers.Add("Origin", SiteAddress.GetLeftPart(UriPartial.Authority));
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>Gửi nội dung JSON rồi tới file trong một yêu cầu, như app gửi bản sao lưu (M26).</summary>
    public async Task<HttpResponseMessage> SendFileAsync(string path, object body, byte[] file)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new MultipartFormDataContent
            {
                { JsonContent.Create(body), "request" },
                { new ByteArrayContent(file), "file", "backup.gpg" },
            },
        };
        request.Headers.Add("Origin", SiteAddress.GetLeftPart(UriPartial.Authority));
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return problem.GetProperty("code").GetString();
    }

    public void Dispose() => _client.Dispose();
}
