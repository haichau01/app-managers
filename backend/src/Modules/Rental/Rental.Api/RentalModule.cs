using AppManagers.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Rental.Api.Access;
using Rental.Api.Administration;
using Rental.Application.Access;
using Rental.Application.Administration;
using Rental.Application.Billing;
using Rental.Application.Cashbook;
using Rental.Application.Leasing;
using Rental.Application.Properties;
using Rental.Application.Records;
using Rental.Application.Reports;
using Rental.Application.Trash;

namespace Rental.Api;

/// <summary>Module phòng trọ (mục 17), tách rời rửa xe; Host gọi một lần ở Program.cs.</summary>
public static class RentalModule
{
    /// <summary>
    /// Mọi API phòng trọ đặt chính sách này một lần cho cả nhóm /api/rental. Quyền vào phòng trọ dựa vào việc giao khu,
    /// không dựa vào vai trò (mục 17.2): chủ tiệm, thu ngân chưa được giao khu không vào được.
    /// </summary>
    public const string RentalUsersPolicy = "RentalUsers";

    /// <summary>Trang quản trị phòng trọ (PM14): cấp cao nhất và quản trị.</summary>
    public const string RentalAdministratorsPolicy = "RentalAdministrators";

    public static IServiceCollection AddRentalModule(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(RentalUsersPolicy, policy => policy.RequireAuthenticatedUser().AddRequirements(new RentalUsersRequirement()))
            .AddPolicy(
                RentalAdministratorsPolicy,
                policy => policy.RequireRole(AuthorizationPolicies.AdministratorRole, AuthorizationPolicies.SuperAdminRole));
        services.AddScoped<IAuthorizationHandler, RentalUsersHandler>();

        services.AddScoped<RentalAccess>();
        services.AddHostedService<TrashCleanupWorker>();
        services.AddScoped<PropertySettingsService>();
        services.AddScoped<RoomService>();
        services.AddScoped<ServiceFeeService>();
        services.AddScoped<FundService>();
        services.AddScoped<FundEntryService>();
        services.AddScoped<TenantService>();
        services.AddScoped<LeaseService>();
        services.AddScoped<BillService>();
        services.AddScoped<RentalTrashService>();
        services.AddScoped<RentCollectionService>();
        services.AddScoped<MoveOutService>();
        services.AddScoped<RentalReportService>();
        services.AddScoped<LeaseFundEntryRecorder>();
        services.AddScoped<PropertyAdministrationService>();
        services.AddScoped<PropertyManagerAdministrationService>();
        services.AddScoped<RentalAuditLogService>();
        return services;
    }
}
