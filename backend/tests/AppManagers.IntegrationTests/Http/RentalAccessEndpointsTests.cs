using System.Net;
using AppManagers.IntegrationTests.Database;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>PNT09 và mục 17.2: quyền vào phòng trọ theo việc giao khu, mỗi người chỉ thấy khu của mình, khu bảo trì chỉ xem được.</summary>
public sealed class RentalAccessEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string RentalPrefix = "/api/rental/";
    private const string PropertyPrefix = "/api/rental/properties/{propertyId:long}";
    private const string AdministrationPrefix = "/api/rental/admin/";
    private const string AccessRoute = "GET /api/rental/access";

    // Nhật ký của khu chỉ cấp cao nhất xem (bảng 17.2, 1.46)
    private const string PropertyLogsRoute = "GET /api/rental/properties/{propertyId:long}/audit-logs";

    private readonly RentalTestApp _app = new(database);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CarWashUserWithoutPropertyIsForbiddenEverywhereInRental(bool isCashier)
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var username = await _app.Auth.CreateUserAsync();
        if (isCashier)
        {
            await _app.Auth.MakeCashierAsync(username);
        }

        using var client = await _app.SignInAsync(username);
        var routes = _app.RoutesUnder(RentalPrefix).Where(route => route != AccessRoute).ToList();

        await AssertEveryRouteAnswersAsync(client, propertyId, routes, HttpStatusCode.Forbidden, "FORBIDDEN");

        var access = await client.GetJsonAsync("/api/rental/access");
        Assert.False(access.GetProperty("isSuperAdmin").GetBoolean());
        Assert.Equal(0, access.GetProperty("properties").GetArrayLength());
    }

    [Fact]
    public async Task ManagerSeesOnlyOwnProperty()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var ownPropertyId = await CreatePropertyAsync(superAdmin);
        var otherPropertyId = await CreatePropertyAsync(superAdmin);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, ownPropertyId);
        using var managerScope = manager;

        var properties = (await manager.GetJsonAsync("/api/rental/access")).GetProperty("properties");
        var property = Assert.Single(properties.EnumerateArray());
        Assert.Equal(ownPropertyId, property.GetProperty("id").GetInt64());
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync($"/api/rental/properties/{ownPropertyId}/rooms")).StatusCode);

        // 404 như khu không có thật: không để lộ là có khu đó
        await AssertEveryRouteAnswersAsync(
            manager,
            otherPropertyId,
            [.. _app.RoutesUnder(PropertyPrefix).Where(route => route != PropertyLogsRoute)],
            HttpStatusCode.NotFound,
            "PROPERTY_NOT_FOUND");
        await AssertEveryRouteAnswersAsync(
            manager, ownPropertyId, [.. _app.RoutesUnder(AdministrationPrefix), PropertyLogsRoute], HttpStatusCode.Forbidden, "FORBIDDEN");
        await AssertEveryRouteAnswersAsync(manager, otherPropertyId, [PropertyLogsRoute], HttpStatusCode.Forbidden, "FORBIDDEN");
    }

    // Giao và bỏ giao có tác dụng từ yêu cầu kế tiếp, máy đang bán rửa xe không bị đăng xuất
    [Fact]
    public async Task OwnerEntersRentalOnlyWhileAssigned()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var otherPropertyId = await CreatePropertyAsync(superAdmin);
        var (owner, ownerId, _) = await _app.SignInNewOwnerAsync();
        using var ownerScope = owner;

        (await AssignOwnerAsync(superAdmin, ownerId, propertyId)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/rental/properties/{propertyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/rental/properties/{otherPropertyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/rental/admin/properties")).StatusCode);

        (await superAdmin.SendAsync(HttpMethod.Delete, $"/api/rental/admin/owners/{ownerId}/property")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync($"/api/rental/properties/{propertyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/api/car-wash/sales/catalog")).StatusCode);
    }

    [Fact]
    public async Task OwnerLoweredToCashierLosesRentalAccess()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var (owner, ownerId, username) = await _app.SignInNewOwnerAsync();
        using var ownerScope = owner;
        (await AssignOwnerAsync(superAdmin, ownerId, propertyId)).EnsureSuccessStatusCode();

        await _app.Auth.MakeCashierAsync(username);

        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync($"/api/rental/properties/{propertyId}")).StatusCode);
    }

    [Fact]
    public async Task PropertyUnderMaintenanceIsReadOnlyForItsManager()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var otherPropertyId = await CreatePropertyAsync(superAdmin);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        var (otherManager, _) = await _app.SignInNewManagerAsync(superAdmin, otherPropertyId);
        using var managerScope = manager;
        using var otherManagerScope = otherManager;

        (await superAdmin.SendAsync(
            HttpMethod.Post, $"/api/rental/admin/properties/{propertyId}/start-maintenance", new { reason = "Đối soát sổ" })).EnsureSuccessStatusCode();

        var writeRoutes = _app.RoutesUnder(PropertyPrefix).Where(route => !route.StartsWith("GET ", StringComparison.Ordinal)).ToList();
        await AssertEveryRouteAnswersAsync(manager, propertyId, writeRoutes, HttpStatusCode.Forbidden, "PROPERTY_UNDER_MAINTENANCE");
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync($"/api/rental/properties/{propertyId}/rooms")).StatusCode);

        // Khu khác và cấp cao nhất làm việc bình thường
        Assert.Equal(HttpStatusCode.Created, (await CreateRoomAsync(otherManager, otherPropertyId, "101")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreateRoomAsync(superAdmin, propertyId, "101")).StatusCode);

        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/properties/{propertyId}/end-maintenance")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Created, (await CreateRoomAsync(manager, propertyId, "102")).StatusCode);
    }

    // Mục 17.2: đổi khu, khoá, đặt lại mật khẩu của quản lý khu thì phải đăng nhập lại
    [Fact]
    public async Task ChangingLockingOrResettingManagerEndsSessions()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var otherPropertyId = await CreatePropertyAsync(superAdmin);

        await AssertSessionEndsAsync(userId => superAdmin.SendAsync(
            HttpMethod.Put, $"/api/rental/admin/managers/{userId}", new { propertyId = otherPropertyId, lastName = "Trần", firstName = "Khu" }));
        await AssertSessionEndsAsync(userId => superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/managers/{userId}/lock"));
        await AssertSessionEndsAsync(userId => superAdmin.SendAsync(
            HttpMethod.Post, $"/api/rental/admin/managers/{userId}/reset-password", new { newPassword = "mat-khau-moi-1" }));

        async Task AssertSessionEndsAsync(Func<long, Task<HttpResponseMessage>> changeManager)
        {
            var (manager, userId) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
            using var managerScope = manager;

            (await changeManager(userId)).EnsureSuccessStatusCode();

            Assert.Equal(HttpStatusCode.Unauthorized, (await manager.GetAsync("/api/rental/access")).StatusCode);
        }
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static async Task AssertEveryRouteAnswersAsync(
        ApiTestClient client, long propertyId, IReadOnlyList<string> routes, HttpStatusCode status, string code)
    {
        var answers = new List<string>();
        foreach (var route in routes)
        {
            var response = await SendToPropertyAsync(client, route, propertyId);
            var answer = response.IsSuccessStatusCode ? "" : await ApiTestClient.ReadErrorCodeAsync(response);
            answers.Add($"{route}: {(int)response.StatusCode} {answer}");
        }

        Assert.NotEmpty(routes);
        Assert.Equal(routes.Select(route => $"{route}: {(int)status} {code}"), answers);
    }
}
