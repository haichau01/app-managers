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
    /// <param name="categoryId">Danh mục; danh mục cha gồm cả danh mục con.</param>
    /// <param name="filter">ALL (mặc định) hoặc OUT_OF_STOCK (Hết hoặc âm).</param>
    /// <param name="page">Trang, từ 1.</param>
    /// <param name="pageSize">Số dòng mỗi trang, mặc định 50; máy tính gửi số dòng vừa một màn.</param>
    private static async Task<IResult> ListStockAsync(
        string? search,
        long? categoryId,
        string? filter,
        int? page,
        int? pageSize,
        StockViewService service,
        CancellationToken cancellationToken)
    {
        var selectedFilter = filter ?? StockFilters.All;
        if (!StockFilters.IsKnown(selectedFilter) || !ListQuery.IsValidPage(page, pageSize) || !ListQuery.IsValidSearch(search))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [$"Bộ lọc là ALL hoặc OUT_OF_STOCK; {ListQuery.PageRule}; từ khoá tối đa {ListQuery.MaxSearchLength} ký tự."] });
        }

        return Results.Ok(await service.ListStockAsync(new StockListFilter(search, categoryId, selectedFilter, ListQuery.PageOf(page, pageSize)), cancellationToken));
    }

    /// <param name="page">Trang, từ 1.</param>
    /// <param name="pageSize">Số dòng mỗi trang, mặc định 50; máy tính gửi số dòng vừa một màn.</param>
    private static async Task<IResult> ListMovementsAsync(long productId, int? page, int? pageSize, StockViewService service, CancellationToken cancellationToken)
    {
        if (!ListQuery.IsValidPage(page, pageSize))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["page"] = [$"Cần {ListQuery.PageRule}."] });
        }

        return Results.Ok(await service.ListMovementsAsync(productId, ListQuery.PageOf(page, pageSize), cancellationToken));
    }
}
