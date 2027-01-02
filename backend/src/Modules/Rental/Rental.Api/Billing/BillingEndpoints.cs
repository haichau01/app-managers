using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Billing;
using Rental.Application.Cashbook;

namespace Rental.Api.Billing;

/// <summary>Chốt chỉ số, hoá đơn tháng, thu tiền (PF03–PF06; PM08–PM10). Quyền theo khu do use case kiểm tra, như PropertyEndpoints.</summary>
internal static class BillingEndpoints
{
    public static IEndpointRouteBuilder MapBillingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var property = endpoints.MapGroup("/properties/{propertyId:long}");

        property.MapGet("/meter-sheet", GetMeterSheetAsync);
        property.MapGet("/bills", ListBillsAsync);
        property.MapPost("/bills", CreateBillsAsync);
        property.MapPost("/bills/preview", PreviewBillsAsync);
        property.MapGet("/bills/{billId:long}", GetBillAsync);
        property.MapPut("/bills/{billId:long}/adjustments", SetAdjustmentsAsync);
        property.MapPost("/bills/{billId:long}/cancel", CancelBillAsync);
        property.MapDelete("/bills/{billId:long}", MoveBillToTrashAsync).RequireAuthorization(RentalModule.RentalAdministratorsPolicy);
        property.MapPost("/bills/{billId:long}/restore", RestoreBillAsync).RequireAuthorization(RentalModule.RentalAdministratorsPolicy);
        property.MapPost("/leases/{leaseId:long}/rent-receipts", CollectRentAsync);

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

    private static Task<IReadOnlyList<BillPreview>> PreviewBillsAsync(
        long propertyId, NewBillsInput body, BillService service, CancellationToken cancellationToken) =>
        service.PreviewAsync(propertyId, body, cancellationToken);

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

    /// <param name="confirmedCode">Mã hoá đơn người dùng gõ lại để chắc là xoá đúng hoá đơn (PF26).</param>
    private static async Task<IResult> MoveBillToTrashAsync(
        long propertyId, long billId, string? confirmedCode, BillTrashService service, CancellationToken cancellationToken)
    {
        await service.MoveToTrashAsync(propertyId, billId, confirmedCode, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RestoreBillAsync(
        long propertyId, long billId, BillTrashService service, CancellationToken cancellationToken)
    {
        await service.RestoreAsync(propertyId, billId, cancellationToken);
        return Results.NoContent();
    }

    private static Task<FundEntryReference> CollectRentAsync(
        long propertyId, long leaseId, RentReceiptInput body, RentCollectionService service, CancellationToken cancellationToken) =>
        service.CollectAsync(propertyId, leaseId, body, cancellationToken);

    internal sealed record CancelBillBody(string? Reason);
}
