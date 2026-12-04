using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Cashbook;
using CarWash.Application.Catalog;
using CarWash.Infrastructure.Repositories.Cashbook;
using CarWash.Infrastructure.Repositories.Catalog;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Infrastructure;

public static class CarWashInfrastructureSetup
{
    public static IServiceCollection AddCarWashInfrastructure(this IServiceCollection services)
    {
        // Bảng của CarWash nằm chung AppDbContext để ghi trong một transaction (mục 1 thiết kế source base)
        services.AddSingleton(new EntityConfigurationAssembly(typeof(CarWashInfrastructureSetup).Assembly));

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IFundRepository, FundRepository>();
        services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
        return services;
    }
}
