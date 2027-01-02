using System.Globalization;
using System.Security.Claims;
using AppManagers.Shared.Auth;
using AppManagers.Shared.Trash;
using CarWash.Application.Trash;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Trash;

/// <summary>
/// Thùng rác rửa xe (F54, M28). Chủ tiệm vào được nhưng chỉ xoá, khôi phục mục chưa dùng lần nào; use case kiểm tra (bảng 2.2).
/// </summary>
internal static class TrashEndpoints
{
    public static IEndpointRouteBuilder MapTrashEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var trash = endpoints.MapGroup("/trash").RequireAuthorization(AuthorizationPolicies.Owner);
        trash.MapGet("", ListAsync);
        trash.MapPost("", DeleteAsync);
        trash.MapGet("/deletion-impact", PreviewDeletionAsync);
        trash.MapGet("/{entryId:long}/restore-impact", PreviewRestoreAsync);
        trash.MapPost("/{entryId:long}/restore", RestoreAsync);
        trash.MapDelete("/{entryId:long}", PurgeAsync);
        return endpoints;
    }

    private static Task<IReadOnlyList<TrashItem>> ListAsync(TrashService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    /// <param name="kind">INVOICE, PRODUCT... theo từ vựng.</param>
    private static Task<DeletionImpact> PreviewDeletionAsync(
        string? kind, long entityId, ClaimsPrincipal user, TrashService service, CancellationToken cancellationToken) =>
        service.PreviewDeletionAsync(kind, entityId, ActorOf(user), cancellationToken);

    private static async Task<IResult> DeleteAsync(DeleteBody body, ClaimsPrincipal user, TrashService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(body.Kind, body.EntityId, body.ConfirmedName, body.Fingerprint, ActorOf(user), cancellationToken);
        return Results.NoContent();
    }

    private static Task<DeletionImpact> PreviewRestoreAsync(
        long entryId, ClaimsPrincipal user, TrashService service, CancellationToken cancellationToken) =>
        service.PreviewRestoreAsync(entryId, ActorOf(user), cancellationToken);

    private static async Task<IResult> RestoreAsync(
        long entryId, RestoreBody body, ClaimsPrincipal user, TrashService service, CancellationToken cancellationToken)
    {
        await service.RestoreAsync(entryId, body.Fingerprint, ActorOf(user), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> PurgeAsync(
        long entryId, string? confirmedName, ClaimsPrincipal user, TrashService service, CancellationToken cancellationToken)
    {
        await service.PurgeAsync(entryId, confirmedName, ActorOf(user), cancellationToken);
        return Results.NoContent();
    }

    private static TrashActor ActorOf(ClaimsPrincipal user) => new(
        long.Parse(
            user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Phiên đăng nhập thiếu id người dùng."),
            CultureInfo.InvariantCulture),
        CarWashAccess.IsAdministrator(user));

    internal sealed record DeleteBody(string? Kind, long EntityId, string? ConfirmedName, string? Fingerprint);

    internal sealed record RestoreBody(string? Fingerprint);
}
