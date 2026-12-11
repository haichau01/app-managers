using System.Net;
using System.Text.RegularExpressions;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Auth.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Vai trò mới của phòng trọ (mục 2.1, 2.2, 17.2): quản lý khu không chạm được API nào của rửa xe và trang quản trị rửa xe;
/// cấp cao nhất có mọi quyền của chủ tiệm.
/// </summary>
public sealed partial class RoleAccessEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    // Trang quản trị rửa xe (M20), ngoài nhóm /api/car-wash
    private static readonly string[] CarWashAdministrationRoutes = ["GET /api/users", "GET /api/audit-logs", "GET /api/settings/shop"];

    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public RoleAccessEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    // Kế hoạch phòng trọ L4: duyệt mọi endpoint, nên endpoint thêm sau cũng được thử
    [Fact]
    public async Task PropertyManagerIsForbiddenEverywhereInCarWash()
    {
        using var manager = await SignInAsync(UserRole.PropertyManager);
        var routes = CarWashRoutes().Concat(CarWashAdministrationRoutes).ToList();

        var notForbidden = new List<string>();
        foreach (var route in routes)
        {
            var response = await SendAsync(manager, route);
            if (response.StatusCode != HttpStatusCode.Forbidden)
            {
                notForbidden.Add($"{route}: {(int)response.StatusCode}");
            }
        }

        Assert.NotEmpty(routes);
        Assert.Empty(notForbidden);
    }

    // Bảng 2.2 (1.33): cấp cao nhất có mọi quyền của chủ tiệm
    [Fact]
    public async Task SuperAdminReachesOwnerOnlyApis()
    {
        using var superAdmin = await SignInAsync(UserRole.SuperAdmin);

        string[] routes = ["GET /api/car-wash/funds", "GET /api/car-wash/stock", "GET /api/car-wash/pending-orders/count", "GET /api/users", "GET /api/audit-logs"];
        var statuses = new List<string>();
        foreach (var route in routes)
        {
            statuses.Add($"{route}: {(int)(await SendAsync(superAdmin, route)).StatusCode}");
        }

        Assert.Equal(routes.Select(route => $"{route}: 200"), statuses);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private async Task<ApiTestClient> SignInAsync(UserRole role)
    {
        var username = await _auth.CreateUserAsync();
        await _auth.SetRoleAsync(username, role);

        var client = new ApiTestClient(_app);
        await client.LoginAsync(username);
        return client;
    }

    // Tham số đường dẫn thay bằng 1: quyền được kiểm tra trước khi tìm dữ liệu, nên id có hay không đều phải 403
    private static Task<HttpResponseMessage> SendAsync(ApiTestClient client, string route)
    {
        var methodAndPath = route.Split(' ', 2);
        return client.SendAsync(new HttpMethod(methodAndPath[0]), RouteParameter().Replace(methodAndPath[1], "1"));
    }

    private IEnumerable<string> CarWashRoutes() =>
        _app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])
                .Select(method => $"{method} /{endpoint.RoutePattern.RawText?.Trim('/')}"))
            .Where(route => route.Contains(" /api/car-wash/", StringComparison.Ordinal));

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();
}
