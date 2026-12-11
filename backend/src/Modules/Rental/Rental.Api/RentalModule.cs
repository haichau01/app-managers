using AppManagers.Shared.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Rental.Api;

/// <summary>Module phòng trọ (mục 17), tách rời rửa xe (D2); Host gọi một lần ở Program.cs.</summary>
public static class RentalModule
{
    /// <summary>
    /// Mọi API phòng trọ đặt chính sách này một lần cho cả nhóm /api/rental. Quyền vào phòng trọ dựa vào việc giao khu,
    /// không dựa vào vai trò (mục 17.2, D22): chủ tiệm, thu ngân chưa được giao khu không vào được.
    /// </summary>
    public const string RentalUsersPolicy = "RentalUsers";

    public static IServiceCollection AddRentalModule(this IServiceCollection services)
    {
        // shortcut: chỉ cấp cao nhất; thêm "có dòng giao khu" ở R2, khi có bảng rental.property_managers
        services.AddAuthorizationBuilder()
            .AddPolicy(RentalUsersPolicy, policy => policy.RequireRole(AuthorizationPolicies.SuperAdminRole));
        return services;
    }
}
