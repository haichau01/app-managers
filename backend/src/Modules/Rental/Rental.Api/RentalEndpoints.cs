using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Rental.Api.Administration;
using Rental.Api.Billing;
using Rental.Api.Cashbook;
using Rental.Api.Leasing;
using Rental.Api.Properties;
using Rental.Api.Reports;
using Rental.Api.Trash;
using Rental.Application.Access;

namespace Rental.Api;

/// <summary>Mọi API của module ở /api/rental/...; Host gọi một lần ở Program.cs.</summary>
public static class RentalEndpoints
{
    public static IEndpointRouteBuilder MapRentalEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Ngoài nhóm, vì chủ tiệm chưa được giao khu cũng hỏi được "tôi vào được khu nào" (trả danh sách trống)
        // để React biết có hiện nút Phòng trọ không. Chỉ trả quyền của chính người hỏi
        endpoints.MapGet("/api/rental/access", GetAccessAsync).RequireAuthorization();

        var rental = endpoints.MapGroup("/api/rental").RequireAuthorization(RentalModule.RentalUsersPolicy);
        rental.MapPropertyEndpoints();
        rental.MapCashbookEndpoints();
        rental.MapLeasingEndpoints();
        rental.MapBillingEndpoints();
        rental.MapRentalReportEndpoints();
        rental.MapRentalTrashEndpoints();

        var administration = rental.MapGroup("/admin").RequireAuthorization(RentalModule.RentalAdministratorsPolicy);
        administration.MapPropertyAdministrationEndpoints();
        administration.MapPropertyManagerEndpoints();
        administration.MapLeasingAdministrationEndpoints();
        administration.MapAllPropertiesReportEndpoint();
        return endpoints;
    }

    private static Task<RentalAccessView> GetAccessAsync(RentalAccess access, CancellationToken cancellationToken) =>
        access.GetViewAsync(cancellationToken);
}
