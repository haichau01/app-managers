using AppManagers.Shared.Auth;
using AppManagers.Shared.Auth.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace AppManagers.Host.Auth;

internal static class AuthSetup
{
    public static IServiceCollection AddSessionAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(SessionAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, configureOptions: null);

        services.AddAuthorizationBuilder()
            // Mặc định mọi endpoint phải đăng nhập; endpoint mở cho mọi người phải ghi rõ AllowAnonymous (mục 6)
            .SetFallbackPolicy(SignedInUnlessNoEndpoint())
            .AddPolicy(
                AuthorizationPolicies.Owner,
                policy => policy.RequireRole(
                    AuthorizationPolicies.OwnerRole, AuthorizationPolicies.AdministratorRole, AuthorizationPolicies.SuperAdminRole))
            .AddPolicy(
                AuthorizationPolicies.SuperAdmin,
                policy => policy.RequireRole(AuthorizationPolicies.AdministratorRole, AuthorizationPolicies.SuperAdminRole))
            .AddPolicy(
                AuthorizationPolicies.CarWashUsers,
                policy => policy.RequireRole(
                    AuthorizationPolicies.OwnerRole,
                    AuthorizationPolicies.CashierRole,
                    AuthorizationPolicies.AdministratorRole,
                    AuthorizationPolicies.SuperAdminRole));

        return services;
    }

    // FallbackPolicy áp cả khi không tìm thấy endpoint. Khi đó không có dữ liệu gì để bảo vệ, nên cho qua để trả 404
    // (đường dẫn API sai, file thiếu) thay vì 401
    private static AuthorizationPolicy SignedInUnlessNoEndpoint() =>
        new AuthorizationPolicyBuilder()
            .RequireAssertion(context => IsSignedIn(context) || HasNoEndpoint(context))
            .Build();

    private static bool IsSignedIn(AuthorizationHandlerContext context) => context.User.Identity?.IsAuthenticated == true;

    private static bool HasNoEndpoint(AuthorizationHandlerContext context) =>
        context.Resource is HttpContext httpContext && httpContext.GetEndpoint() is null;
}
