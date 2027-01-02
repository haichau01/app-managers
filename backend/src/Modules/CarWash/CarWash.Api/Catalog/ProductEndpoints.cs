using AppManagers.Shared.Auth;
using CarWash.Application.Catalog;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Catalog;

/// <summary>Quản lý hàng hoá, dịch vụ (M11; F05–F08): chỉ chủ tiệm, vì có giá vốn (bảng 2.2).</summary>
internal static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var products = endpoints.MapGroup("/products").RequireAuthorization(AuthorizationPolicies.Owner);

        products.MapGet("", ListAsync);
        products.MapGet("/{productId:long}", GetAsync);
        products.MapPost("", CreateAsync);
        products.MapPut("/{productId:long}", UpdateAsync);
        products.MapPost("/{productId:long}/discontinue", DiscontinueAsync);
        products.MapPost("/{productId:long}/resume", ResumeAsync);
        products.MapPost("/{productId:long}/start-stock-tracking", StartStockTrackingAsync);
        products.MapPost("/{productId:long}/stop-stock-tracking", StopStockTrackingAsync);
        products.MapDelete("/{productId:long}", DeleteAsync);
        products.MapPost("/{productId:long}/soft-delete", SoftDeleteAsync).RequireAuthorization(AuthorizationPolicies.SuperAdmin);

        return endpoints;
    }

    private static Task<IReadOnlyList<ProductSummary>> ListAsync(ProductAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    private static Task<ProductSummary> GetAsync(long productId, ProductAdministrationService service, CancellationToken cancellationToken) =>
        service.GetAsync(productId, cancellationToken);

    private static async Task<IResult> CreateAsync(CreateProductBody body, ProductAdministrationService service, CancellationToken cancellationToken)
    {
        if (MissingRequiredFields(body.CategoryId, body.SalePrice) is { } missing)
        {
            return missing;
        }

        // Không có trạng thái mặc định: form luôn gửi, thiếu hoặc lạ là lỗi phía app
        if (body.Status is not { } status || !ProductStatuses.IsKnown(status))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Chọn trạng thái."] });
        }

        var created = await service.CreateAsync(body.ToInput(), status, cancellationToken);
        return Results.Created($"/api/car-wash/products/{created.Id}", created);
    }

    private static async Task<IResult> UpdateAsync(long productId, ProductBody body, ProductAdministrationService service, CancellationToken cancellationToken)
    {
        if (MissingRequiredFields(body.CategoryId, body.SalePrice) is { } missing)
        {
            return missing;
        }

        await service.UpdateAsync(productId, body.ToInput(), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DiscontinueAsync(long productId, ProductAdministrationService service, CancellationToken cancellationToken)
    {
        await service.DiscontinueAsync(productId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ResumeAsync(long productId, ProductAdministrationService service, CancellationToken cancellationToken)
    {
        await service.ResumeAsync(productId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> StartStockTrackingAsync(long productId, ProductAdministrationService service, CancellationToken cancellationToken)
    {
        await service.StartStockTrackingAsync(productId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> StopStockTrackingAsync(long productId, ProductAdministrationService service, CancellationToken cancellationToken)
    {
        await service.StopStockTrackingAsync(productId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteAsync(long productId, ProductAdministrationService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(productId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> SoftDeleteAsync(long productId, ProductAdministrationService service, CancellationToken cancellationToken)
    {
        await service.SoftDeleteAsync(productId, cancellationToken);
        return Results.NoContent();
    }

    // Danh mục và giá bán không có giá trị mặc định: lỡ thiếu trường thì không được thành giá 0đ
    private static IResult? MissingRequiredFields(long? categoryId, long? salePrice)
    {
        var errors = new Dictionary<string, string[]>();
        if (categoryId is null)
        {
            errors["categoryId"] = ["Chọn danh mục."];
        }

        if (salePrice is null)
        {
            errors["salePrice"] = ["Nhập giá bán."];
        }

        return errors.Count == 0 ? null : Results.ValidationProblem(errors);
    }

    /// <summary>Các ô của form M11. Công tắc thiếu thì tắt, giá vốn thiếu thì 0 (mặc định ở mục 5.2, 9.3).</summary>
    internal record ProductBody(
        long? CategoryId,
        string? Name,
        long? SalePrice,
        string? DiscountType,
        long? DiscountAmount,
        decimal? DiscountPercent,
        string? Unit,
        bool AllowsFractionalQuantity,
        bool RequiresPriceAtSale,
        decimal? CostPrice)
    {
        // Chỉ gọi sau MissingRequiredFields. Thiếu tên thì coi như để trống: miền báo "Tên hàng hoá không được trống"
        public ProductInput ToInput() => new(
            CategoryId.GetValueOrDefault(),
            Name ?? "",
            SalePrice.GetValueOrDefault(),
            DiscountType,
            DiscountAmount,
            DiscountPercent,
            Unit,
            AllowsFractionalQuantity,
            RequiresPriceAtSale,
            CostPrice ?? 0);
    }

    internal sealed record CreateProductBody(
        long? CategoryId,
        string? Name,
        long? SalePrice,
        string? DiscountType,
        long? DiscountAmount,
        decimal? DiscountPercent,
        string? Unit,
        bool AllowsFractionalQuantity,
        bool RequiresPriceAtSale,
        decimal? CostPrice,
        string? Status)
        : ProductBody(CategoryId, Name, SalePrice, DiscountType, DiscountAmount, DiscountPercent, Unit, AllowsFractionalQuantity, RequiresPriceAtSale, CostPrice);
}
