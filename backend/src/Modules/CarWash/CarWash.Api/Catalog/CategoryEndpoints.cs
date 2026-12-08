using AppManagers.Shared.Auth;
using CarWash.Application.Catalog;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Catalog;

/// <summary>Quản lý danh mục (M10; F03, F04, F39): chỉ chủ tiệm (bảng 2.2).</summary>
internal static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var categories = endpoints.MapGroup("/categories").RequireAuthorization(AuthorizationPolicies.Owner);

        categories.MapGet("", ListAsync);
        categories.MapPost("", CreateAsync);
        categories.MapPut("/{categoryId:long}/name", RenameAsync);
        categories.MapPut("/{categoryId:long}/parent", MoveAsync);
        categories.MapPost("/{categoryId:long}/hide", HideAsync);
        categories.MapPost("/{categoryId:long}/show", ShowAsync);
        categories.MapPost("/{categoryId:long}/move-up", MoveUpAsync);
        categories.MapPost("/{categoryId:long}/move-down", MoveDownAsync);
        categories.MapDelete("/{categoryId:long}", DeleteAsync);

        return endpoints;
    }

    private static Task<IReadOnlyList<CategorySummary>> ListAsync(CategoryAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    private static async Task<IResult> CreateAsync(CreateCategoryBody body, CategoryAdministrationService service, CancellationToken cancellationToken)
    {
        // Thiếu tên thì coi như để trống: miền báo "Tên danh mục không được trống"
        var categoryId = await service.CreateAsync(body.Name ?? "", body.ParentId, cancellationToken);
        return Results.Created($"/api/car-wash/categories/{categoryId}", new CreatedCategoryResponse(categoryId));
    }

    private static async Task<IResult> RenameAsync(long categoryId, RenameCategoryBody body, CategoryAdministrationService service, CancellationToken cancellationToken)
    {
        await service.RenameAsync(categoryId, body.Name ?? "", cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> MoveAsync(long categoryId, MoveCategoryBody body, CategoryAdministrationService service, CancellationToken cancellationToken)
    {
        // parentId trống: thành danh mục cấp 1
        await service.MoveAsync(categoryId, body.ParentId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> HideAsync(long categoryId, CategoryAdministrationService service, CancellationToken cancellationToken)
    {
        await service.HideAsync(categoryId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ShowAsync(long categoryId, CategoryAdministrationService service, CancellationToken cancellationToken)
    {
        await service.ShowAsync(categoryId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> MoveUpAsync(long categoryId, CategoryAdministrationService service, CancellationToken cancellationToken)
    {
        await service.MoveUpAsync(categoryId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> MoveDownAsync(long categoryId, CategoryAdministrationService service, CancellationToken cancellationToken)
    {
        await service.MoveDownAsync(categoryId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteAsync(long categoryId, CategoryAdministrationService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(categoryId, cancellationToken);
        return Results.NoContent();
    }

    internal sealed record CreateCategoryBody(string? Name, long? ParentId);

    internal sealed record RenameCategoryBody(string? Name);

    internal sealed record MoveCategoryBody(long? ParentId);

    internal sealed record CreatedCategoryResponse(long Id);
}
