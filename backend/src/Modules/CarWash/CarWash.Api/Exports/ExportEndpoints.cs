using System.Security.Claims;
using AppManagers.Shared.Auth;
using CarWash.Application.Cashbook;
using CarWash.Application.Reports;
using CarWash.Application.Reports.Exports;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Exports;

/// <summary>Dạng trả về của API xuất: file Excel, hoặc JSON để app dựng bản in, lưu PDF (M19, thiết kế 1.26).</summary>
internal static class ExportFormats
{
    public const string Xlsx = "XLSX";
    public const string Json = "JSON";

    public static bool IsKnown(string format) => format is Xlsx or Json;
}

/// <summary>
/// Xuất báo cáo M19 (F29, F33, F43; mục 10): chỉ chủ tiệm vì có số dư quỹ, giá vốn, lợi nhuận (bảng 2.2).
/// Excel và bản in dựng từ cùng một <see cref="ExportDocument"/> nên luôn cùng số liệu.
/// </summary>
internal static class ExportEndpoints
{
    private const string PeriodRule = "Cần ngày from, to dạng 2026-12-01.";
    private const string FormatRule = "format là XLSX hoặc JSON.";
    private const char PartSeparator = ',';

    public static IEndpointRouteBuilder MapExportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var exports = endpoints.MapGroup("/exports").RequireAuthorization(AuthorizationPolicies.Owner);

        exports.MapGet("/funds", ExportFundsAsync);
        exports.MapGet("/report-categories", ExportCategoriesAsync);
        exports.MapGet("/report-products", ExportProductsAsync);
        exports.MapGet("/report-products/{productId:long}/invoices", ExportProductInvoicesAsync);
        exports.MapGet("/expenses", ExportExpensesAsync);
        exports.MapGet("/debts", ExportDebtsAsync);
        exports.MapGet("/stock", ExportStockAsync);

        return endpoints;
    }

    /// <param name="parts">Các phần cách nhau bởi dấu phẩy: CASH, BANK_ACCOUNTS, TOTAL; trống là cả ba (M19).</param>
    /// <param name="format">XLSX (mặc định) hoặc JSON.</param>
    private static async Task<IResult> ExportFundsAsync(
        DateOnly? from,
        DateOnly? to,
        string? parts,
        string? format,
        ClaimsPrincipal user,
        FundReportExporter exporter,
        CancellationToken cancellationToken)
    {
        var selectedParts = parts?.Split(PartSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            ?? [FundScopes.Cash, FundScopes.BankAccounts, FundScopes.Total];
        var hasValidParts = selectedParts.Length > 0 && selectedParts.All(FundScopes.IsKnown);
        if (from is not { } fromDate || to is not { } toDate || !hasValidParts || !IsKnownFormat(format))
        {
            return Invalid($"{PeriodRule} Chọn ít nhất một phần CASH, BANK_ACCOUNTS, TOTAL. {FormatRule}");
        }

        return Respond(await exporter.CreateAsync(fromDate, toDate, selectedParts, AuthorOf(user), cancellationToken), format);
    }

    /// <param name="profit">true: thêm cột Giá vốn và Lợi nhuận gộp như khi bật "Hiện lợi nhuận".</param>
    private static async Task<IResult> ExportCategoriesAsync(
        DateOnly? from,
        DateOnly? to,
        bool? profit,
        string? format,
        ClaimsPrincipal user,
        SalesReportExporter exporter,
        CancellationToken cancellationToken)
    {
        if (from is not { } fromDate || to is not { } toDate || !IsKnownFormat(format))
        {
            return Invalid($"{PeriodRule} {FormatRule}");
        }

        var filter = new SalesExportFilter(fromDate, toDate, profit ?? false);
        return Respond(await exporter.CategoriesAsync(filter, AuthorOf(user), cancellationToken), format);
    }

    private static async Task<IResult> ExportProductsAsync(
        DateOnly? from,
        DateOnly? to,
        long? categoryId,
        long? parentCategoryId,
        string? search,
        bool? profit,
        string? format,
        ClaimsPrincipal user,
        SalesReportExporter exporter,
        CancellationToken cancellationToken)
    {
        if (from is not { } fromDate || to is not { } toDate || !ListQuery.IsValidSearch(search) || !IsKnownFormat(format))
        {
            return Invalid($"{PeriodRule} Từ khoá tối đa {ListQuery.MaxSearchLength} ký tự. {FormatRule}");
        }

        var filter = new SalesExportFilter(fromDate, toDate, profit ?? false);
        return Respond(await exporter.ProductsAsync(filter, categoryId, parentCategoryId, search, AuthorOf(user), cancellationToken), format);
    }

    private static async Task<IResult> ExportProductInvoicesAsync(
        long productId,
        DateOnly? from,
        DateOnly? to,
        long? categoryId,
        long? parentCategoryId,
        string? sort,
        string? direction,
        bool? profit,
        string? format,
        ClaimsPrincipal user,
        SalesReportExporter exporter,
        CancellationToken cancellationToken)
    {
        var selectedSort = sort ?? ProductInvoiceSorts.CompletedAt;
        var selectedDirection = direction ?? SortDirections.Descending;
        if (from is not { } fromDate
            || to is not { } toDate
            || !ProductInvoiceSorts.IsKnown(selectedSort)
            || !SortDirections.IsKnown(selectedDirection)
            || !IsKnownFormat(format))
        {
            return Invalid($"{PeriodRule} Cột sắp xếp và chiều ASC, DESC hợp lệ. {FormatRule}");
        }

        var filter = new SalesExportFilter(fromDate, toDate, profit ?? false);
        var document = await exporter.ProductInvoicesAsync(filter, productId, categoryId, parentCategoryId, selectedSort, selectedDirection, AuthorOf(user), cancellationToken);
        return Respond(document, format);
    }

    private static async Task<IResult> ExportExpensesAsync(
        DateOnly? from,
        DateOnly? to,
        string? format,
        ClaimsPrincipal user,
        ExpenseReportExporter exporter,
        CancellationToken cancellationToken) =>
        from is { } fromDate && to is { } toDate && IsKnownFormat(format)
            ? Respond(await exporter.CreateAsync(fromDate, toDate, AuthorOf(user), cancellationToken), format)
            : Invalid($"{PeriodRule} {FormatRule}");

    private static async Task<IResult> ExportDebtsAsync(string? format, ClaimsPrincipal user, DebtReportExporter exporter, CancellationToken cancellationToken) =>
        IsKnownFormat(format) ? Respond(await exporter.CreateAsync(AuthorOf(user), cancellationToken), format) : Invalid(FormatRule);

    private static async Task<IResult> ExportStockAsync(string? format, ClaimsPrincipal user, StockReportExporter exporter, CancellationToken cancellationToken) =>
        IsKnownFormat(format) ? Respond(await exporter.CreateAsync(AuthorOf(user), cancellationToken), format) : Invalid(FormatRule);

    private static bool IsKnownFormat(string? format) => format is null || ExportFormats.IsKnown(format);

    private static IResult Respond(ExportDocument document, string? format) =>
        format == ExportFormats.Json
            ? Results.Ok(document)
            : Results.File(ExcelExportWriter.Write(document), ExcelExportWriter.ContentType, $"{document.FileName}.xlsx");

    private static IResult Invalid(string rule) => Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [rule] });

    // Mục 10.1: "người lập" là họ tên đầy đủ, có sẵn trong phiên đăng nhập
    private static string AuthorOf(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Name) ?? throw new InvalidOperationException("Phiên đăng nhập thiếu họ tên.");
}
