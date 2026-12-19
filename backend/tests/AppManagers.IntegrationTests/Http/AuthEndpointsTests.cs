using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Đăng nhập qua HTTP (F01, bước 6): cookie phiên, 401 và 403 dạng ProblemDetails, chặn yêu cầu ghi từ trang lạ.</summary>
public sealed class AuthEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    // App chạy sau Caddy qua HTTPS; trình duyệt chỉ gửi cookie Secure qua HTTPS
    private static readonly Uri SiteAddress = new("https://localhost");

    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public AuthEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    [Fact]
    public async Task LoginSetsAProtectedSessionCookieAndReturnsTheUser()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();

        var response = await PostAsync(client, "/api/auth/login", LoginBody(username, AuthTestServices.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("__Host-session=", cookie, StringComparison.Ordinal);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("Thử", body.GetProperty("firstName").GetString());
        Assert.Equal("Nguyễn Thử", body.GetProperty("fullName").GetString());
        Assert.False(body.TryGetProperty("displayName", out _));
        Assert.Equal("OWNER", body.GetProperty("role").GetString());
        Assert.False(body.TryGetProperty("sessionToken", out _));
    }

    [Fact]
    public async Task CurrentUserNeedsALogin()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();

        var beforeLogin = await client.GetAsync(new Uri("/api/auth/me", UriKind.Relative), TestContext.Current.CancellationToken);
        await PostAsync(client, "/api/auth/login", LoginBody(username, AuthTestServices.Password));
        var afterLogin = await client.GetAsync(new Uri("/api/auth/me", UriKind.Relative), TestContext.Current.CancellationToken);

        // Không chuyển hướng tới trang đăng nhập: React nhận 401 và tự mở M01
        Assert.Equal(HttpStatusCode.Unauthorized, beforeLogin.StatusCode);
        Assert.Equal("UNAUTHENTICATED", await ReadErrorCodeAsync(beforeLogin));
        Assert.Equal(HttpStatusCode.OK, afterLogin.StatusCode);
    }

    // Mục 3.2 (1.15): tên cho nút tài khoản, họ tên đầy đủ cho chỗ khác; phiên đọc lại từ DB ở mỗi yêu cầu
    [Fact]
    public async Task CurrentUserHasFirstNameAndFullName()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();
        await PostAsync(client, "/api/auth/login", LoginBody(username, AuthTestServices.Password));

        var response = await client.GetAsync(new Uri("/api/auth/me", UriKind.Relative), TestContext.Current.CancellationToken);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("Thử", body.GetProperty("firstName").GetString());
        Assert.Equal("Nguyễn Thử", body.GetProperty("fullName").GetString());
        Assert.False(body.TryGetProperty("displayName", out _));
    }

    [Fact]
    public async Task LogoutEndsTheSessionAndClearsTheCookie()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();
        await PostAsync(client, "/api/auth/login", LoginBody(username, AuthTestServices.Password));

        var logout = await PostAsync(client, "/api/auth/logout", new { });
        var afterLogout = await client.GetAsync(new Uri("/api/auth/me", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Contains("__Host-session=;", Assert.Single(logout.Headers.GetValues("Set-Cookie")), StringComparison.Ordinal);
        Assert.Equal("\"cache\"", Assert.Single(logout.Headers.GetValues("Clear-Site-Data")));
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    // Phiên đã hết ở máy chủ: đăng xuất vẫn xoá cookie trên máy, không trả 401
    [Fact]
    public async Task LogoutWithoutSessionStillClearsTheCookie()
    {
        using var client = CreateClient();

        var logout = await PostAsync(client, "/api/auth/logout", new { });

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Contains("__Host-session=;", Assert.Single(logout.Headers.GetValues("Set-Cookie")), StringComparison.Ordinal);
    }

    // T36: một địa chỉ thử quá 10 lần trong 15 phút với cùng một tên thì bị chặn với tên đó
    [Fact]
    public async Task EleventhLoginAttemptForOneUsernameIsRejected()
    {
        using var client = CreateClient();
        for (var attempt = 1; attempt <= 10; attempt++)
        {
            var allowed = await PostAsync(client, "/api/auth/login", LoginBody("nguoi-la", "mat-khau-sai"));
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        var rejected = await PostAsync(client, "/api/auth/login", LoginBody("NGUOI-LA", "mat-khau-sai"));

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.Equal("TOO_MANY_ATTEMPTS", await ReadErrorCodeAsync(rejected));
    }

    // T36: mọi điện thoại của tiệm có thể chung một địa chỉ; một người thử sai tên khác không chặn được người khác
    [Fact]
    public async Task OtherUsersStillSignInWhenOneUsernameIsBlocked()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();
        for (var attempt = 1; attempt <= 11; attempt++)
        {
            await PostAsync(client, "/api/auth/login", LoginBody("nguoi-la", "mat-khau-sai"));
        }

        var response = await PostAsync(client, "/api/auth/login", LoginBody(username, AuthTestServices.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // T36: mọi tên từ một địa chỉ cộng lại quá 60 lần trong 15 phút thì chặn cả địa chỉ, để không làm máy chủ chậm
    [Fact]
    public async Task SixtyFirstLoginAttemptFromOneAddressIsRejected()
    {
        using var client = CreateClient();
        for (var attempt = 1; attempt <= 60; attempt++)
        {
            var allowed = await PostAsync(client, "/api/auth/login", LoginBody($"nguoi-la-{attempt}", "mat-khau-sai"));
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        var rejected = await PostAsync(client, "/api/auth/login", LoginBody("nguoi-la-61", "mat-khau-sai"));

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    // Tên dài bất thường không được giữ trong bộ đếm: mọi tên như vậy chung một nhóm với tên trống
    [Fact]
    public async Task VeryLongUsernamesShareOneAttemptCounter()
    {
        using var client = CreateClient();
        for (var attempt = 1; attempt <= 10; attempt++)
        {
            await PostAsync(client, "/api/auth/login", LoginBody(new string('a', 100 + attempt), "mat-khau-sai"));
        }

        var rejected = await PostAsync(client, "/api/auth/login", LoginBody(new string('b', 500), "mat-khau-sai"));

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    // T36: đổi mật khẩu đã đăng nhập nên chia theo tài khoản; quá 10 lần trong 15 phút thì bị chặn
    [Fact]
    public async Task EleventhPasswordChangeForOneAccountIsRejected()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();
        await PostAsync(client, "/api/auth/login", LoginBody(username, AuthTestServices.Password));
        for (var attempt = 1; attempt <= 10; attempt++)
        {
            var allowed = await PostAsync(client, "/api/auth/change-password", WrongPasswordChange());
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        var rejected = await PostAsync(client, "/api/auth/change-password", WrongPasswordChange());

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    [Fact]
    public async Task WrongPasswordIsABadRequestWithTheVietnameseMessage()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();

        var response = await PostAsync(client, "/api/auth/login", LoginBody(username, "mat-khau-sai"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("INVALID_CREDENTIALS", problem.GetProperty("code").GetString());
        Assert.Equal("Tên đăng nhập hoặc mật khẩu không đúng.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task ChangedPasswordSignsThisDeviceOut()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();
        await PostAsync(client, "/api/auth/login", LoginBody(username, AuthTestServices.Password));

        var change = await PostAsync(client, "/api/auth/change-password", new { currentPassword = AuthTestServices.Password, newPassword = "mat-khau-moi-123" });
        var afterChange = await client.GetAsync(new Uri("/api/auth/me", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterChange.StatusCode);
    }

    [Fact]
    public async Task WrongMethodOnExistingApiReturnsMethodNotAllowedProblem()
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();
        await PostAsync(client, "/api/auth/login", LoginBody(username, AuthTestServices.Password));

        var response = await PostAsync(client, "/api/auth/me", new { });

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("METHOD_NOT_ALLOWED", await ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task AnonymousUserGetsUnauthorizedEvenForWrongMethod()
    {
        using var client = CreateClient();

        var response = await PostAsync(client, "/api/auth/me", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Trang lạ không dùng được cookie phiên để gửi thay người dùng (mục 6 thiết kế source base)
    [Theory]
    [InlineData(null)]
    [InlineData("https://trang-la.example")]
    [InlineData("http://localhost")]
    public async Task WriteFromAnotherOriginIsRejected(string? origin)
    {
        var username = await _auth.CreateUserAsync();
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(LoginBody(username, AuthTestServices.Password)) };
        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("ORIGIN_NOT_ALLOWED", await ReadErrorCodeAsync(response));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static object LoginBody(string username, string password) =>
        new { username, password, installationId = AuthTestServices.NewInstallationId(), deviceName = "Android, Chrome" };

    private static object WrongPasswordChange() => new { currentPassword = "mat-khau-sai", newPassword = "mat-khau-moi-123" };

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("Origin", SiteAddress.GetLeftPart(UriPartial.Authority));
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return problem.GetProperty("code").GetString();
    }

    private HttpClient CreateClient() => _app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SiteAddress });
}
