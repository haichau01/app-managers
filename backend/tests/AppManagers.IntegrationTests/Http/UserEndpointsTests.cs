using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Quản lý người dùng qua HTTP (F37, M20): chỉ chủ tiệm, JSON không có mật khẩu, người bị khoá mất phiên ngay.</summary>
public sealed class UserEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public UserEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    [Fact]
    public async Task OwnerCreatesACashierAndTheListHasNoSecrets()
    {
        using var owner = await SignInOwnerAsync();
        var username = $"tn{Guid.NewGuid():N}"[..12];

        var created = await owner.SendAsync(HttpMethod.Post, "/api/users", new { username, lastName = "Trần", firstName = "Bình", password = AuthTestServices.Password, role = "CASHIER" });
        var list = await owner.GetJsonAsync("/api/users");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("id").GetInt64();
        var cashier = list.EnumerateArray().Single(user => user.GetProperty("id").GetInt64() == id);
        Assert.Equal("Trần Bình", cashier.GetProperty("fullName").GetString());
        Assert.Equal("CASHIER", cashier.GetProperty("role").GetString());
        Assert.Equal("ACTIVE", cashier.GetProperty("status").GetString());
        Assert.Equal(
            ["firstName", "fullName", "id", "lastName", "role", "status", "username"],
            cashier.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
    }

    // Không có vai trò mặc định: thiếu trường thì báo, không thành chủ tiệm
    [Fact]
    public async Task CreateWithoutRoleIsAValidationError()
    {
        using var owner = await SignInOwnerAsync();

        var response = await owner.SendAsync(HttpMethod.Post, "/api/users", new { username = "thungan1", firstName = "Bình", password = AuthTestServices.Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Vai trò phải là chữ: số lạ như 5 không được lọt xuống tới ràng buộc của cơ sở dữ liệu thành lỗi 500
    [Fact]
    public async Task RoleAsANumberIsABadRequest()
    {
        using var owner = await SignInOwnerAsync();

        var response = await owner.SendAsync(HttpMethod.Post, "/api/users", new { username = "thungan2", firstName = "Bình", password = AuthTestServices.Password, role = 5 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OwnerLockingThemselvesIsForbiddenWithItsCode()
    {
        var username = await _auth.CreateUserAsync();
        var ownerId = await _auth.FindUserIdAsync(username);
        using var owner = new ApiTestClient(_app);
        await owner.LoginAsync(username);

        var response = await owner.SendAsync(HttpMethod.Post, $"/api/users/{ownerId}/lock");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("CANNOT_CHANGE_SELF", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // TC F37: máy của người bị khoá nhận 401 ở lần gọi kế tiếp, React đưa về M01
    [Fact]
    public async Task LockedUsersOpenSessionGets401OnItsNextCall()
    {
        using var owner = await SignInOwnerAsync();
        var username = await _auth.CreateUserAsync();
        var userId = await _auth.FindUserIdAsync(username);
        using var lockedDevice = new ApiTestClient(_app);
        await lockedDevice.LoginAsync(username);

        var lockResponse = await owner.SendAsync(HttpMethod.Post, $"/api/users/{userId}/lock");
        var nextCall = await lockedDevice.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, lockResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, nextCall.StatusCode);
    }

    // Bảng 2.2: quản lý người dùng chỉ chủ tiệm
    [Fact]
    public async Task CashierCannotListOrCreateUsers()
    {
        var cashierName = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(cashierName);
        using var cashier = new ApiTestClient(_app);
        await cashier.LoginAsync(cashierName);

        var list = await cashier.GetAsync("/api/users");
        var create = await cashier.SendAsync(HttpMethod.Post, "/api/users", new { username = "nguoimoi", firstName = "Mới", password = AuthTestServices.Password, role = "OWNER" });

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    // F54: xoá là đăng xuất ngay; tên đăng nhập dùng lại được; khôi phục thì vào lại được. Đơn cũ không đụng tới vì dòng người dùng còn
    [Fact]
    public async Task DeletedUserIsSignedOutAndCanBeRestored()
    {
        var administratorName = await _auth.CreateUserAsync();
        await _auth.SetRoleAsync(administratorName, AppManagers.Shared.Auth.Domain.UserRole.Administrator);
        using var administrator = new ApiTestClient(_app);
        await administrator.LoginAsync(administratorName);
        var username = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(username);
        var userId = await _auth.FindUserIdAsync(username);
        using var cashier = new ApiTestClient(_app);
        await cashier.LoginAsync(username);
        using var owner = await SignInOwnerAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await owner.SendAsync(HttpMethod.Delete, $"/api/users/{userId}?confirmedName={username}")).StatusCode);
        Assert.Equal(
            "CONFIRMED_NAME_MISMATCH", await ApiTestClient.ReadErrorCodeAsync(await administrator.SendAsync(HttpMethod.Delete, $"/api/users/{userId}?confirmedName=sai")));
        Assert.Equal(HttpStatusCode.NoContent, (await administrator.SendAsync(HttpMethod.Delete, $"/api/users/{userId}?confirmedName={username}")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await cashier.GetAsync("/api/auth/me")).StatusCode);
        Assert.DoesNotContain((await administrator.GetJsonAsync("/api/users")).EnumerateArray(), user => user.GetProperty("id").GetInt64() == userId);
        Assert.Contains((await administrator.GetJsonAsync("/api/users/trash")).EnumerateArray(), user => user.GetProperty("id").GetInt64() == userId);

        Assert.Equal(HttpStatusCode.NoContent, (await administrator.SendAsync(HttpMethod.Post, $"/api/users/{userId}/restore")).StatusCode);
        await cashier.LoginAsync(username);
        Assert.Equal(HttpStatusCode.OK, (await cashier.GetAsync("/api/auth/me")).StatusCode);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private async Task<ApiTestClient> SignInOwnerAsync()
    {
        var client = new ApiTestClient(_app);
        await client.LoginAsync(await _auth.CreateUserAsync());
        return client;
    }
}
