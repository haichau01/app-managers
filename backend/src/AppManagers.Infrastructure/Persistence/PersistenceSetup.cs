using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.Infrastructure.Persistence;

public static class PersistenceSetup
{
    public static IServiceCollection AddAppManagersPersistence(this IServiceCollection services, string connectionString)
    {
        // Không bật EnableRetryOnFailure: chỉ UnitOfWork chạy lại, và chỉ khi deadlock (mục 5 thiết kế source base)
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }
}
