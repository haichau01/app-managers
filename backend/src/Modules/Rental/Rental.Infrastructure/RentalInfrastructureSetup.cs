using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Rental.Application.Abstractions;
using Rental.Application.Trash;
using Rental.Domain.Cashbook;
using Rental.Domain.Common;
using Rental.Domain.Leasing;
using Rental.Infrastructure.Configurations;
using Rental.Infrastructure.Queries;
using Rental.Infrastructure.Repositories;
using Rental.Infrastructure.Trash;

namespace Rental.Infrastructure;

public static class RentalInfrastructureSetup
{
    public static IServiceCollection AddRentalInfrastructure(this IServiceCollection services)
    {
        // Bảng phòng trọ nằm chung AppDbContext để ghi cùng transaction với người dùng, bộ đếm
        services.AddSingleton(new EntityConfigurationAssembly(typeof(RentalInfrastructureSetup).Assembly));

        services.AddSingleton(new KnownConstraint("ux_rental_properties_code", RentalErrors.PropertyCodeTaken));
        services.AddSingleton(new KnownConstraint("ux_rental_rooms_code_property_id", RentalErrors.RoomCodeTaken));
        services.AddSingleton(new KnownConstraint("ux_rental_property_managers_user_id", RentalErrors.AccountAlreadyAssigned));
        services.AddSingleton(new KnownConstraint("ux_rental_funds_name_property_id", CashbookErrors.FundNameTaken));
        services.AddSingleton(new KnownConstraint(LeaseConfiguration.OneActiveLeasePerRoom, LeasingErrors.RoomNotVacant));

        services.AddScoped<IPropertyRepository, PropertyRepository>();
        services.AddScoped<IPropertyManagerRepository, PropertyManagerRepository>();
        services.AddScoped<IPropertyQueries, PropertyQueries>();
        services.AddScoped<IPropertyManagerQueries, PropertyManagerQueries>();
        services.AddScoped<IRentalAuditLogQueries, RentalAuditLogQueries>();
        services.AddScoped<IRentalAuditLogger, RentalAuditLogger>();
        services.AddScoped<ICashbookRepository, CashbookRepository>();
        services.AddScoped<ICashbookQueries, CashbookQueries>();
        services.AddScoped<ILeasingRepository, LeasingRepository>();
        services.AddScoped<IRentalTrashRepository, RentalTrashRepository>();
        services.AddScoped<ILeasingQueries, LeasingQueries>();
        services.AddScoped<IBillingRepository, BillingRepository>();
        services.AddScoped<IBillingQueries, BillingQueries>();
        services.AddScoped<IRentalReportQueries, RentalReportQueries>();
        services.AddScoped<ITestDataEraser, RentalTestDataEraser>();
        services.AddSingleton(RentalBackup.Data);
        return services;
    }
}
