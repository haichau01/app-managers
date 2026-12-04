using AppManagers.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Infrastructure;

public static class CarWashInfrastructureSetup
{
    public static IServiceCollection AddCarWashInfrastructure(this IServiceCollection services)
    {
        // Bảng của CarWash nằm chung AppDbContext để ghi trong một transaction (mục 1 thiết kế source base)
        services.AddSingleton(new EntityConfigurationAssembly(typeof(CarWashInfrastructureSetup).Assembly));
        return services;
    }
}
