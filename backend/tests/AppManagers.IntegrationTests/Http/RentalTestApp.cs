using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Auth.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rental.Application.Administration;

namespace AppManagers.IntegrationTests.Http;

/// <summary>App với cơ sở dữ liệu thử, kèm cách tạo nhanh khu trọ và người dùng các vai trò qua API.</summary>
internal sealed partial class RentalTestApp : IAsyncDisposable
{
    private static int _lastPropertyNumber;

    private readonly WebApplicationFactory<Program> _app;

    public RentalTestApp(MigratedDatabaseFixture database)
    {
        Auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    public AuthTestServices Auth { get; }

    /// <summary>Mỗi cơ sở dữ liệu chỉ có một cấp cao nhất, nên các test trong lớp dùng chung tài khoản này.</summary>
    public async Task<ApiTestClient> SignInSuperAdminAsync()
    {
        var username = await Auth.QueryAsync(dbContext => dbContext.Set<User>()
            .Where(user => user.Role == UserRole.SuperAdmin)
            .Select(user => user.Username)
            .SingleOrDefaultAsync(TestContext.Current.CancellationToken));
        if (username is null)
        {
            username = await Auth.CreateUserAsync();
            await Auth.SetRoleAsync(username, UserRole.SuperAdmin);
        }

        return await SignInAsync(username);
    }

    public async Task<ApiTestClient> SignInAsync(string username)
    {
        var client = new ApiTestClient(_app);
        await client.LoginAsync(username);
        return client;
    }

    /// <summary>Tài khoản quản lý khu mới, tạo ở PM14 rồi đăng nhập.</summary>
    public async Task<(ApiTestClient Client, long UserId)> SignInNewManagerAsync(ApiTestClient superAdmin, long propertyId)
    {
        var username = $"quanly{Guid.NewGuid():N}"[..20];
        var response = await superAdmin.SendAsync(
            HttpMethod.Post,
            "/api/rental/admin/managers",
            new { propertyId, username, lastName = "Trần", firstName = "Khu", password = AuthTestServices.Password });
        var userId = await ReadIdAsync(response);
        return (await SignInAsync(username), userId);
    }

    /// <summary>Chủ tiệm đã đăng nhập, chưa được giao khu.</summary>
    public async Task<(ApiTestClient Client, long UserId, string Username)> SignInNewOwnerAsync()
    {
        var username = await Auth.CreateUserAsync();
        return (await SignInAsync(username), await Auth.FindUserIdAsync(username), username);
    }

    public static async Task<long> CreatePropertyAsync(ApiTestClient superAdmin, string name = "Khu thử") =>
        await ReadIdAsync(await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody(NewPropertyCode(), name)));

    /// <summary>Phần xoá hẳn các mục của khu mà TrashCleanupWorker làm mỗi giờ.</summary>
    public async Task PurgeExpiredItemsAsync()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<Rental.Application.Trash.RentalTrashService>().PurgeExpiredAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Việc TrashCleanupWorker làm mỗi giờ.</summary>
    public async Task DeleteExpiredTrashAsync()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PropertyAdministrationService>()
            .DeleteExpiredTrashAsync(TestContext.Current.CancellationToken);
    }

    public static async Task DeletePropertyPermanentlyAsync(ApiTestClient superAdmin, long propertyId, string code)
    {
        (await MoveToTrashAsync(superAdmin, propertyId, code)).EnsureSuccessStatusCode();
        (await superAdmin.SendAsync(HttpMethod.Delete, $"/api/rental/admin/trash/{propertyId}?confirmedCode={code}")).EnsureSuccessStatusCode();
    }

    public static Task<HttpResponseMessage> MoveToTrashAsync(ApiTestClient superAdmin, long propertyId, string confirmedCode) =>
        superAdmin.SendAsync(HttpMethod.Delete, $"/api/rental/admin/properties/{propertyId}?confirmedCode={confirmedCode}");

    public static object PropertyBody(string code, string name = "Khu thử") =>
        new { code, name, address = "12 Lê Lợi", electricityPrice = 3_500, waterPricing = "PER_CUBIC_METER", waterPrice = 20_000 };

    /// <summary>Mã ngắn chưa dùng: K và ba chữ cái, vì mỗi khu cần mã riêng.</summary>
    public static string NewPropertyCode()
    {
        var number = Interlocked.Increment(ref _lastPropertyNumber);
        return string.Concat("K", Letter(number / 676), Letter(number / 26), Letter(number));

        static string Letter(int value) => ((char)('A' + (value % 26))).ToString();
    }

    public static Task<HttpResponseMessage> CreateRoomAsync(ApiTestClient client, long propertyId, string code) =>
        client.SendAsync(
            HttpMethod.Post, $"/api/rental/properties/{propertyId}/rooms", new { code, rent = 2_000_000, maxOccupants = 3, isUnderRepair = false });

    public static Task<HttpResponseMessage> AssignOwnerAsync(ApiTestClient superAdmin, long userId, long propertyId) =>
        superAdmin.SendAsync(HttpMethod.Put, $"/api/rental/admin/owners/{userId}/property", new { propertyId });

    public static async Task<long> ReadIdAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return body.GetProperty("id").GetInt64();
    }

    /// <summary>Mọi API có đường dẫn bắt đầu như vậy, dạng "GET /api/...". API thêm sau cũng được thử.</summary>
    public IReadOnlyList<string> RoutesUnder(string pathPrefix) =>
    [
        .. _app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])
                .Select(method => $"{method} /{endpoint.RoutePattern.RawText?.Trim('/')}"))
            .Where(route => route.Split(' ', 2)[1].StartsWith(pathPrefix, StringComparison.Ordinal)),
    ];

    /// <summary>Gọi một API với khu cho trước, các tham số khác là 1 và nội dung trống: quyền phải được xét trước dữ liệu.</summary>
    public static Task<HttpResponseMessage> SendToPropertyAsync(ApiTestClient client, string route, long propertyId)
    {
        var methodAndPath = route.Split(' ', 2);
        var method = new HttpMethod(methodAndPath[0]);
        var path = OtherParameter().Replace(methodAndPath[1].Replace("{propertyId:long}", $"{propertyId}", StringComparison.Ordinal), "1");
        return client.SendAsync(method, path, method == HttpMethod.Get ? null : new { });
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await Auth.DisposeAsync();
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex OtherParameter();
}
