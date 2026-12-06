using System.Security.Claims;
using CarWash.Api.Sales;
using CarWash.Application.Reports;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Reports;

/// <summary>Tổng quan M02 (F35): cả hai vai trò; thu ngân chỉ hôm nay, máy chủ từ chối ngày khác (bảng 2.2).</summary>
internal static class OverviewEndpoints
{
    public static IEndpointRouteBuilder MapOverviewEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/overview", GetAsync);
        return endpoints;
    }

    /// <param name="from">Ngày bắt đầu theo giờ Việt Nam: Hôm nay, đầu tuần hoặc đầu tháng.</param>
    /// <param name="to">Ngày kết thúc, gồm trọn ngày đó.</param>
    private static async Task<IResult> GetAsync(
        DateOnly? from,
        DateOnly? to,
        ClaimsPrincipal user,
        OverviewService service,
        CancellationToken cancellationToken)
    {
        if (from is not { } fromDate || to is not { } toDate)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = ["Cần ngày from, to dạng 2026-12-01."] });
        }

        return Results.Ok(await service.GetAsync(fromDate, toDate, SalesActors.From(user), cancellationToken));
    }
}
