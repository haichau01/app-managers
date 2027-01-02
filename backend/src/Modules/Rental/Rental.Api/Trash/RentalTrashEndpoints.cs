using AppManagers.Shared.Trash;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Trash;

namespace Rental.Api.Trash;

/// <summary>Thùng rác của một khu (PF26). Quyền theo khu và theo mục đã dùng hay chưa do use case kiểm tra, như PropertyEndpoints.</summary>
internal static class RentalTrashEndpoints
{
    public static IEndpointRouteBuilder MapRentalTrashEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var trash = endpoints.MapGroup("/properties/{propertyId:long}/trash");
        trash.MapGet("", ListAsync);
        trash.MapPost("", DeleteAsync);
        trash.MapGet("/deletion-impact", PreviewDeletionAsync);
        trash.MapGet("/{entryId:long}/restore-impact", PreviewRestoreAsync);
        trash.MapPost("/{entryId:long}/restore", RestoreAsync);
        trash.MapDelete("/{entryId:long}", PurgeAsync);
        return endpoints;
    }

    private static Task<IReadOnlyList<TrashItem>> ListAsync(long propertyId, RentalTrashService service, CancellationToken cancellationToken) =>
        service.ListAsync(propertyId, cancellationToken);

    /// <param name="kind">ROOM, TENANT, BILL, FUND_ENTRY, FUND hoặc SERVICE_FEE.</param>
    private static Task<DeletionImpact> PreviewDeletionAsync(
        long propertyId, string? kind, long? entityId, RentalTrashService service, CancellationToken cancellationToken) =>
        service.PreviewDeletionAsync(propertyId, kind, entityId ?? 0, cancellationToken);

    private static async Task<IResult> DeleteAsync(
        long propertyId, DeleteBody body, RentalTrashService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(propertyId, body.Kind, body.EntityId, body.ConfirmedName, body.Fingerprint, cancellationToken);
        return Results.NoContent();
    }

    private static Task<DeletionImpact> PreviewRestoreAsync(
        long propertyId, long entryId, RentalTrashService service, CancellationToken cancellationToken) =>
        service.PreviewRestoreAsync(propertyId, entryId, cancellationToken);

    private static async Task<IResult> RestoreAsync(
        long propertyId, long entryId, RestoreBody body, RentalTrashService service, CancellationToken cancellationToken)
    {
        await service.RestoreAsync(propertyId, entryId, body.Fingerprint, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> PurgeAsync(
        long propertyId, long entryId, string? confirmedName, RentalTrashService service, CancellationToken cancellationToken)
    {
        await service.PurgeAsync(propertyId, entryId, confirmedName, cancellationToken);
        return Results.NoContent();
    }

    internal sealed record DeleteBody(string? Kind, long EntityId, string? ConfirmedName, string? Fingerprint);

    internal sealed record RestoreBody(string? Fingerprint);
}
