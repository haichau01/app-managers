using AppManagers.Shared.Auth;
using CarWash.Application.Cashbook;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Cashbook;

/// <summary>Loại chi (M14, M20; F52): chỉ chủ tiệm (bảng 2.2).</summary>
internal static class ExpenseTypeEndpoints
{
    public static IEndpointRouteBuilder MapExpenseTypeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var types = endpoints.MapGroup("/expense-types").RequireAuthorization(AuthorizationPolicies.Owner);

        types.MapGet("", ListAsync);
        types.MapPost("", CreateAsync);
        types.MapPut("/{expenseTypeId:long}", RenameAsync);
        types.MapPost("/{expenseTypeId:long}/deactivate", DeactivateAsync);
        types.MapPost("/{expenseTypeId:long}/activate", ActivateAsync);

        return endpoints;
    }

    private static Task<IReadOnlyList<ExpenseTypeSummary>> ListAsync(ExpenseTypeAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    private static async Task<IResult> CreateAsync(ExpenseTypeBody body, ExpenseTypeAdministrationService service, CancellationToken cancellationToken)
    {
        var expenseTypeId = await service.CreateAsync(body.Name ?? "", cancellationToken);
        return Results.Created($"/api/car-wash/expense-types/{expenseTypeId}", new { Id = expenseTypeId });
    }

    private static async Task<IResult> RenameAsync(
        long expenseTypeId,
        ExpenseTypeBody body,
        ExpenseTypeAdministrationService service,
        CancellationToken cancellationToken)
    {
        await service.RenameAsync(expenseTypeId, body.Name ?? "", cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeactivateAsync(long expenseTypeId, ExpenseTypeAdministrationService service, CancellationToken cancellationToken)
    {
        await service.DeactivateAsync(expenseTypeId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ActivateAsync(long expenseTypeId, ExpenseTypeAdministrationService service, CancellationToken cancellationToken)
    {
        await service.ActivateAsync(expenseTypeId, cancellationToken);
        return Results.NoContent();
    }

    internal sealed record ExpenseTypeBody(string? Name);
}
