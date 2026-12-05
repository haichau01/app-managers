using AppManagers.Shared.Auth.Application;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.Infrastructure.Security;

public static class SecuritySetup
{
    public static IServiceCollection AddAppManagersSecurity(this IServiceCollection services) =>
        services
            .AddSingleton<IPasswordHasher, PasswordHasher>()
            .AddSingleton<ISessionTokens, SessionTokens>();
}
