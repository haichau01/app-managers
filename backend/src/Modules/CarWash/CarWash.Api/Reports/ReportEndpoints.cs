using AppManagers.Shared.Auth;
using CarWash.Application.Reports;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Reports;

/// <summary>Báo cáo doanh thu 3 cấp M15–M17 (F30–F32, F47): chỉ chủ tiệm vì có giá vốn, lợi nhuận (bảng 2.2, NT20).</summary>
internal static class ReportEndpoints
{
    private const string PeriodRule = "Cần ngày from, to dạng 2026-12-01.";

    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var reports = endpoints.MapGroup("/reports").RequireAuthorization(AuthorizationPolicies.Owner);

        reports.MapGet("/categories", GetCategoryReportAsync);
        reports.MapGet("/expenses", GetExpenseReportAsync);
        reports.MapGet("/products", GetProductReportAsync);
        reports.MapGet("/products/{productId:long}/invoices", ListProductInvoicesAsync);

        return endpoints;
    }

    /// <param name="from">Ngày bắt đầu theo giờ Việt Nam.</param>
    /// <param name="to">Ngày kết thúc, gồm trọn ngày đó.</param>
    private static async Task<IResult> GetCategoryReportAsync(DateOnly? from, DateOnly? to, SalesReportService service, CancellationToken cancellationToken)
    {
        if (from is not { } fromDate || to is not { } toDate)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [PeriodRule] });
        }

        return Results.Ok(await service.GetCategoryReportAsync(fromDate, toDate, cancellationToken));
    }

    /// <summary>Khoản chi theo loại, kèm từng phiếu (M27, F53).</summary>
    private static async Task<IResult> GetExpenseReportAsync(DateOnly? from, DateOnly? to, ExpenseReportService service, CancellationToken cancellationToken) =>
        from is { } fromDate && to is { } toDate
            ? Results.Ok(await service.GetAsync(fromDate, toDate, cancellationToken))
            : Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [PeriodRule] });

    /// <param name="categoryId">Danh mục lúc bán; danh mục cha gồm các con. Trống là "Tất cả".</param>
    /// <param name="parentCategoryId">Có khi mở dòng danh mục con ở M15.</param>
    /// <param name="search">Mã hoặc tên hàng.</param>
    private static async Task<IResult> GetProductReportAsync(
        DateOnly? from,
        DateOnly? to,
        long? categoryId,
        long? parentCategoryId,
        string? search,
        SalesReportService service,
        CancellationToken cancellationToken)
    {
        if (from is not { } fromDate || to is not { } toDate || !ListQuery.IsValidSearch(search))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [$"{PeriodRule} Từ khoá tối đa {ListQuery.MaxSearchLength} ký tự."] });
        }

        return Results.Ok(await service.GetProductReportAsync(fromDate, toDate, categoryId, parentCategoryId, search, cancellationToken));
    }

    /// <param name="categoryId">Đi từ M15: danh mục lúc bán.</param>
    /// <param name="sort">COMPLETED_AT (mặc định), QUANTITY, LIST_AMOUNT, NET_REVENUE, DIFFERENCE, COST_AMOUNT, GROSS_PROFIT.</param>
    /// <param name="direction">DESC (mặc định) hoặc ASC.</param>
    /// <param name="page">Trang, từ 1.</param>
    /// <param name="pageSize">Số dòng mỗi trang, mặc định 50; máy tính gửi số dòng vừa một màn.</param>
    private static async Task<IResult> ListProductInvoicesAsync(
        long productId,
        DateOnly? from,
        DateOnly? to,
        long? categoryId,
        long? parentCategoryId,
        string? sort,
        string? direction,
        int? page,
        int? pageSize,
        SalesReportService service,
        CancellationToken cancellationToken)
    {
        var selectedSort = sort ?? ProductInvoiceSorts.CompletedAt;
        var selectedDirection = direction ?? SortDirections.Descending;
        if (from is not { } fromDate
            || to is not { } toDate
            || !ProductInvoiceSorts.IsKnown(selectedSort)
            || !SortDirections.IsKnown(selectedDirection)
            || !ListQuery.IsValidPage(page, pageSize))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [$"{PeriodRule} Cột sắp xếp và chiều ASC, DESC hợp lệ; {ListQuery.PageRule}."] });
        }

        var filter = new ProductInvoiceFilter(productId, fromDate, toDate, categoryId, parentCategoryId, selectedSort, selectedDirection, ListQuery.PageOf(page, pageSize));
        return Results.Ok(await service.ListProductInvoicesAsync(filter, cancellationToken));
    }
}
