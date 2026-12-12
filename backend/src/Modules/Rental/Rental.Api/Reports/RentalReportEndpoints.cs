using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Reports;

namespace Rental.Api.Reports;

/// <summary>Tổng quan và báo cáo tháng (PF07, PF17–PF19; PM01, PM13). Quyền theo khu do use case kiểm tra; tổng các khu chỉ cấp cao nhất.</summary>
internal static class RentalReportEndpoints
{
    public static IEndpointRouteBuilder MapRentalReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var property = endpoints.MapGroup("/properties/{propertyId:long}");

        property.MapGet("/overview", GetOverviewAsync);
        property.MapGet("/report", GetReportAsync);
        return endpoints;
    }

    public static IEndpointRouteBuilder MapAllPropertiesReportEndpoint(this IEndpointRouteBuilder administration)
    {
        administration.MapGet("/report", GetAllPropertiesReportAsync);
        return administration;
    }

    private static Task<PropertyOverview> GetOverviewAsync(
        long propertyId, RentalReportService service, CancellationToken cancellationToken) =>
        service.GetOverviewAsync(propertyId, cancellationToken);

    /// <param name="period">Tháng, dạng 2026-12.</param>
    private static Task<PropertyReport> GetReportAsync(
        long propertyId, string? period, RentalReportService service, CancellationToken cancellationToken) =>
        service.GetAsync(propertyId, period, cancellationToken);

    private static Task<AllPropertiesReport> GetAllPropertiesReportAsync(
        string? period, RentalReportService service, CancellationToken cancellationToken) =>
        service.GetAllAsync(period, cancellationToken);
}
