using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Reports;

namespace Rental.Api.Reports;

/// <summary>Tổng quan và báo cáo tháng (PF07, PF17–PF19, PF23; PM01, PM13). Quyền theo khu do use case kiểm tra; tổng các khu chỉ cấp cao nhất.</summary>
internal static class RentalReportEndpoints
{
    public static IEndpointRouteBuilder MapRentalReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var property = endpoints.MapGroup("/properties/{propertyId:long}");

        property.MapGet("/overview", GetOverviewAsync);
        property.MapGet("/report", GetReportAsync);
        property.MapGet("/report/excel", ExportReportAsync);
        return endpoints;
    }

    public static IEndpointRouteBuilder MapAllPropertiesReportEndpoint(this IEndpointRouteBuilder administration)
    {
        administration.MapGet("/report", GetAllPropertiesReportAsync);
        administration.MapGet("/report/excel", ExportAllPropertiesReportAsync);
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

    private static async Task<IResult> ExportReportAsync(
        long propertyId,
        string? period,
        RentalReportService service,
        ClaimsPrincipal user,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var report = await service.GetAsync(propertyId, period, cancellationToken);
        return ExcelFile($"BaoCaoNhaTro_{report.PropertyCode}", period, [report], user, timeProvider);
    }

    private static async Task<IResult> ExportAllPropertiesReportAsync(
        string? period, RentalReportService service, ClaimsPrincipal user, TimeProvider timeProvider, CancellationToken cancellationToken) =>
        ExcelFile("BaoCaoNhaTro", period, (await service.GetAllAsync(period, cancellationToken)).Properties, user, timeProvider);

    // Use case đã kiểm tra period, nên tới đây chắc chắn có dạng 2026-12
    private static IResult ExcelFile(
        string fileName, string? period, IReadOnlyList<PropertyReport> reports, ClaimsPrincipal user, TimeProvider timeProvider)
    {
        var createdByName = user.FindFirstValue(ClaimTypes.Name) ?? throw new InvalidOperationException("Phiên đăng nhập thiếu họ tên.");
        var content = RentalReportWorkbook.Write(period!, reports, createdByName, timeProvider.GetUtcNow());
        return Results.File(content, RentalReportWorkbook.ContentType, $"{fileName}_{period}.xlsx");
    }
}
