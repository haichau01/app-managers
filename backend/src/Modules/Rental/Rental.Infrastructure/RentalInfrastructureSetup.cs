using AppManagers.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Rental.Application.Abstractions;
using Rental.Domain.Common;
using Rental.Infrastructure.Queries;
using Rental.Infrastructure.Repositories;

namespace Rental.Infrastructure;

public static class RentalInfrastructureSetup
{
    public static IServiceCollection AddRentalInfrastructure(this IServiceCollection services)
    {
        // Bảng phòng trọ nằm chung AppDbContext để ghi cùng transaction với người dùng, bộ đếm (kế hoạch phòng trọ, mục 1)
        services.AddSingleton(new EntityConfigurationAssembly(typeof(RentalInfrastructureSetup).Assembly));

        services.AddSingleton(new KnownConstraint("ux_rental_properties_code", RentalErrors.PropertyCodeTaken));
        services.AddSingleton(new KnownConstraint("ux_rental_rooms_code_property_id", RentalErrors.RoomCodeTaken));
        services.AddSingleton(new KnownConstraint("ux_rental_property_managers_user_id", RentalErrors.AccountAlreadyAssigned));

        services.AddScoped<IPropertyRepository, PropertyRepository>();
        services.AddScoped<IPropertyManagerRepository, PropertyManagerRepository>();
        services.AddScoped<IPropertyQueries, PropertyQueries>();
        services.AddScoped<IPropertyManagerQueries, PropertyManagerQueries>();
        services.AddScoped<IRentalAuditLogQueries, RentalAuditLogQueries>();
        services.AddScoped<IRentalAuditLogger, RentalAuditLogger>();
        return services;
    }
}
