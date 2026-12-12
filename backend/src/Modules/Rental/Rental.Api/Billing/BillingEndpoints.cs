using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Billing;

namespace Rental.Api.Billing;

/// <summary>Chốt chỉ số, hoá đơn tháng (PF03, PF04; PM08–PM10). Quyền theo khu do use case kiểm tra, như PropertyEndpoints.</summary>
internal static class BillingEndpoints
{
    public static IEndpointRouteBuilder MapBillingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var property = endpoints.MapGroup("/properties/{propertyId:long}");

        property.MapGet("/meter-sheet", GetMeterSheetAsync);
        property.MapGet("/bills", ListBillsAsync);
        property.MapPost("/bills", CreateBillsAsync);
        property.MapGet("/bills/{billId:long}", GetBillAsync);
        property.MapPut("/bills/{billId:long}/adjustments", SetAdjustmentsAsync);
        property.MapPost("/bills/{billId:long}/cancel", CancelBillAsync);

        return endpoints;
    }

    /// <param name="period">Tháng, dạng 2026-12.</param>
    private static Task<MeterSheet> GetMeterSheetAsync(
        long propertyId, string? period, BillService service, CancellationToken cancellationToken) =>
        service.GetMeterSheetAsync(propertyId, period, cancellationToken);

    private static Task<IReadOnlyList<BillListItem>> ListBillsAsync(
        long propertyId, string? period, BillService service, CancellationToken cancellationToken) =>
        service.ListAsync(propertyId, period, cancellationToken);

    private static Task<IReadOnlyList<BillReference>> CreateBillsAsync(
        long propertyId, NewBillsInput body, BillService service, CancellationToken cancellationToken) =>
        service.CreateAsync(propertyId, body, cancellationToken);

    private static Task<BillDetail> GetBillAsync(long propertyId, long billId, BillService service, CancellationToken cancellationToken) =>
        service.GetAsync(propertyId, billId, cancellationToken);

    private static async Task<IResult> SetAdjustmentsAsync(
        long propertyId, long billId, BillAdjustmentsInput body, BillService service, CancellationToken cancellationToken)
    {
        await service.SetAdjustmentsAsync(propertyId, billId, body, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CancelBillAsync(
        long propertyId, long billId, CancelBillBody body, BillService service, CancellationToken cancellationToken)
    {
        await service.CancelAsync(propertyId, billId, body.Reason, cancellationToken);
        return Results.NoContent();
    }

    internal sealed record CancelBillBody(string? Reason);
}
