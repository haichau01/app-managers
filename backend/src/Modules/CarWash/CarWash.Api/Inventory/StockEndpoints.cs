using AppManagers.Shared.Auth;
using CarWash.Application.Inventory;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Inventory;

/// <summary>Tồn kho M23 và lịch sử nhập xuất (F44): chỉ chủ tiệm vì có giá vốn (bảng 2.2). Thu ngân xem số tồn ở /sales/catalog.</summary>
internal static class StockEndpoints
{
    public static IEndpointRouteBuilder MapStockEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var stock = endpoints.MapGroup("/stock").RequireAuthorization(AuthorizationPolicies.Owner);

        stock.MapGet("", ListStockAsync);
        stock.MapGet("/{productId:long}/movements", ListMovementsAsync);

        return endpoints;
    }

    /// <param name="search">Tên hoặc mã.</param>
    /// <param name="categoryId">Thư mục; thư mục cha gồm cả thư mục con.</param>
    /// <param name="filter">ALL (mặc định) hoặc OUT_OF_STOCK (Hết hoặc âm).</param>
    /// <param name="page">Trang, từ 1.</param>
    private static async Task<IResult> ListStockAsync(
        string? search,
        long? categoryId,
        string? filter,
        int? page,
        StockViewService service,
        CancellationToken cancellationToken)
    {
        var selectedFilter = filter ?? StockFilters.All;
        if (!StockFilters.IsKnown(selectedFilter) || page is < 1)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = ["Bộ lọc là ALL hoặc OUT_OF_STOCK; trang bắt đầu từ 1."] });
        }

        return Results.Ok(await service.ListStockAsync(new StockListFilter(search, categoryId, selectedFilter, page ?? 1), cancellationToken));
    }

    /// <param name="page">Trang, từ 1.</param>
    private static async Task<IResult> ListMovementsAsync(long productId, int? page, StockViewService service, CancellationToken cancellationToken)
    {
        if (page is < 1)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["page"] = ["Trang bắt đầu từ 1."] });
        }

        return Results.Ok(await service.ListMovementsAsync(productId, page ?? 1, cancellationToken));
    }
}
