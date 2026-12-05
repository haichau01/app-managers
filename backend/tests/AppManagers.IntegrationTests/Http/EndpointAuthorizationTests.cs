using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Mọi API phải đăng nhập, trừ vài đường dẫn ghi rõ ở đây (mục 6 thiết kế source base, F02).
/// Thêm API mở cho người chưa đăng nhập thì phải sửa danh sách này, để việc đó luôn được xem xét.
/// </summary>
public sealed class EndpointAuthorizationTests(AppFactory factory) : IClassFixture<AppFactory>
{
    private static readonly string[] AnonymousApiRoutes = ["/api/health", "/api/auth/login"];

    [Fact]
    public void OnlyListedApiRoutesAllowAnonymousUsers()
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

        var anonymousApiRoutes = endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(endpoint => "/" + endpoint.RoutePattern.RawText?.TrimStart('/'))
            .Where(route => route.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal);

        Assert.Equal(AnonymousApiRoutes.Order(StringComparer.Ordinal), anonymousApiRoutes);
    }
}
