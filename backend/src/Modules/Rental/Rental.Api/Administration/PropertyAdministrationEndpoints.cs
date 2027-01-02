using AppManagers.Shared.Records;
using AppManagers.Shared.Trash;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Administration;
using Rental.Application.Properties;
using Rental.Application.Records;
using Rental.Application.Trash;

namespace Rental.Api.Administration;

/// <summary>Thêm, xoá khu, bảo trì khu, nhật ký mọi khu (PM14): chỉ cấp cao nhất. Sửa cài đặt khu ở PropertyEndpoints.</summary>
internal static class PropertyAdministrationEndpoints
{
    public static IEndpointRouteBuilder MapPropertyAdministrationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/properties", ListAsync);
        endpoints.MapPost("/properties", CreateAsync);
        endpoints.MapDelete("/properties/{propertyId:long}", MoveToTrashAsync);
        endpoints.MapGet("/properties/{propertyId:long}/deletion-impact", PreviewDeletionAsync);
        endpoints.MapGet("/trash", ListTrashAsync);
        endpoints.MapPost("/trash/{propertyId:long}/restore", RestoreAsync);
        endpoints.MapDelete("/trash/{propertyId:long}", DeletePermanentlyAsync);
        endpoints.MapPost("/properties/{propertyId:long}/start-maintenance", StartMaintenanceAsync);
        endpoints.MapPost("/properties/{propertyId:long}/end-maintenance", EndMaintenanceAsync);
        endpoints.MapGet("/audit-logs", ListAuditLogsAsync);
        return endpoints;
    }

    private static Task<IReadOnlyList<PropertySummary>> ListAsync(PropertyAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    private static async Task<IResult> CreateAsync(
        CreatePropertyBody body, PropertyAdministrationService service, CancellationToken cancellationToken)
    {
        var input = new PropertySettingsInput(
            body.Name, body.Address, body.ElectricityPrice, body.WaterPricing, body.WaterPrice, body.BillingDay);
        var propertyId = await service.CreateAsync(body.Code, input, cancellationToken);
        return Results.Created($"/api/rental/properties/{propertyId}", new CreatedResponse(propertyId));
    }

    private static Task<DeletionImpact> PreviewDeletionAsync(long propertyId, RentalTrashService service, CancellationToken cancellationToken) =>
        service.PreviewPropertyDeletionAsync(propertyId, cancellationToken);

    /// <param name="confirmedCode">Mã khu người dùng gõ lại để chắc là xoá đúng khu.</param>
    private static async Task<IResult> MoveToTrashAsync(
        long propertyId, string? confirmedCode, PropertyAdministrationService service, CancellationToken cancellationToken)
    {
        await service.MoveToTrashAsync(propertyId, confirmedCode, cancellationToken);
        return Results.NoContent();
    }

    private static Task<RentalTrash> ListTrashAsync(PropertyAdministrationService service, CancellationToken cancellationToken) =>
        service.ListTrashAsync(cancellationToken);

    private static async Task<IResult> RestoreAsync(
        long propertyId, PropertyAdministrationService service, CancellationToken cancellationToken)
    {
        await service.RestoreAsync(propertyId, cancellationToken);
        return Results.NoContent();
    }

    /// <param name="confirmedCode">Mã khu người dùng gõ lại: sau bước này không khôi phục được nữa.</param>
    private static async Task<IResult> DeletePermanentlyAsync(
        long propertyId, string? confirmedCode, PropertyAdministrationService service, CancellationToken cancellationToken)
    {
        await service.DeletePermanentlyAsync(propertyId, confirmedCode, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> StartMaintenanceAsync(
        long propertyId, StartMaintenanceBody body, PropertyAdministrationService service, CancellationToken cancellationToken)
    {
        await service.StartMaintenanceAsync(propertyId, body.Reason, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> EndMaintenanceAsync(
        long propertyId, PropertyAdministrationService service, CancellationToken cancellationToken)
    {
        await service.EndMaintenanceAsync(propertyId, cancellationToken);
        return Results.NoContent();
    }

    /// <param name="propertyId">Trống là mọi khu.</param>
    private static async Task<RentalAuditLogPageResponse> ListAuditLogsAsync(
        long? propertyId,
        DateOnly? from,
        DateOnly? to,
        long? userId,
        string? search,
        string[] action,
        long? before,
        RentalAuditLogService service,
        CancellationToken cancellationToken) =>
        RentalAuditLogPageResponse.Of(await service.ListAsync(propertyId, new AuditLogFilter(from, to, userId, before, AuditLogSearch.Of(search, action)), cancellationToken));

    internal sealed record CreatePropertyBody(
        string? Code, string? Name, string? Address, long? ElectricityPrice, string? WaterPricing, long? WaterPrice, int? BillingDay);

    internal sealed record StartMaintenanceBody(string? Reason);
}
