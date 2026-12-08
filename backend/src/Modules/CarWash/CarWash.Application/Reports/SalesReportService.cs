using AppManagers.Shared.Common;
using CarWash.Application.Common;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Reports;

/// <summary>
/// Báo cáo doanh thu 3 cấp (F30–F32, F47): chỉ chủ tiệm vì có giá vốn, lợi nhuận (bảng 2.2; Api kiểm tra vai trò).
/// Cùng khoảng thời gian, tổng ba cấp và tổng hoá đơn M08 khớp nhau (NT05, NT06).
/// </summary>
public sealed class SalesReportService(IReportQueries queries, TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public async Task<CategoryReport> GetCategoryReportAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var period = PeriodOf(from, to);
        var groups = await queries.ListCategorySalesAsync(CurrentBusinessLine, period.Start, period.End, cancellationToken);
        var rows = CategoryReportBuilder.Build(groups);
        var total = groups.Aggregate(SoldAmounts.Zero, (sum, group) => sum.Add(group.Amounts));
        return new CategoryReport(
            period.From,
            period.To,
            rows.Count,
            total.Quantity,
            total.NetRevenue,
            total.CostAmount,
            total.GrossProfit,
            total.HasMissingCost,
            rows);
    }

    /// <param name="categoryId">Đi từ M15: danh mục lúc bán, danh mục cha gồm các con. Mở trực tiếp: trống, là "Tất cả".</param>
    /// <param name="parentCategoryId">Có khi mở dòng danh mục con ở M15: chỉ phần bán khi con nằm dưới cha này.</param>
    /// <param name="search">Mã hoặc tên hàng.</param>
    public async Task<ProductReport> GetProductReportAsync(
        DateOnly from,
        DateOnly to,
        long? categoryId,
        long? parentCategoryId,
        string? search,
        CancellationToken cancellationToken)
    {
        var period = PeriodOf(from, to);
        var categoryName = categoryId is { } id ? await CategoryNameAsync(id, period, cancellationToken) : null;
        var groups = await queries.ListProductSalesAsync(CurrentBusinessLine, period.Start, period.End, categoryId, parentCategoryId, cancellationToken);
        var matching = Searched(groups, search);
        var total = matching.Aggregate(SoldAmounts.Zero, (sum, group) => sum.Add(group.Amounts));
        return new ProductReport(
            period.From,
            period.To,
            categoryId,
            categoryName,
            IsFiltered: NameRules.Normalize(search).Length > 0,
            matching.Count,
            total.Quantity,
            total.NetRevenue,
            total.CostAmount,
            total.GrossProfit,
            total.HasMissingCost,
            [.. matching
                .OrderByDescending(group => group.Amounts.NetRevenue)
                .ThenBy(group => group.ProductCode, StringComparer.Ordinal)
                .Select(group => new ProductReportRow(
                    group.ProductId,
                    group.ProductCode,
                    group.ProductName,
                    group.Unit,
                    group.Amounts.Quantity,
                    group.Amounts.NetRevenue,
                    group.Amounts.CostAmount,
                    group.Amounts.GrossProfit,
                    group.Amounts.HasMissingCost))]);
    }

    public async Task<ProductInvoicePage> ListProductInvoicesAsync(ProductInvoiceFilter filter, CancellationToken cancellationToken)
    {
        var period = PeriodOf(filter.From, filter.To);
        var product = await queries.FindProductLabelAsync(CurrentBusinessLine, filter.ProductId, period.End, cancellationToken)
            ?? throw ProductErrors.NotFound();
        var categoryName = filter.CategoryId is { } id ? await CategoryNameAsync(id, period, cancellationToken) : null;
        var (totals, items) = await queries.ListProductInvoicesAsync(CurrentBusinessLine, period.Start, period.End, filter, cancellationToken);
        return new ProductInvoicePage(
            period.From,
            period.To,
            filter.ProductId,
            product.Code,
            product.Name,
            filter.CategoryId,
            categoryName,
            totals,
            items,
            filter.Page.Page,
            filter.Page.Size);
    }

    private static List<ProductSalesGroup> Searched(IReadOnlyList<ProductSalesGroup> groups, string? search)
    {
        var text = NameRules.Normalize(search);
        if (text.Length == 0)
        {
            return [.. groups];
        }

        // M16: tìm theo mã hoặc tên; tên không dấu như M03
        var upper = text.ToUpperInvariant();
        var unaccented = DiacriticsRemover.ToUnaccentedLowercase(text);
        return
        [
            .. groups.Where(group =>
                group.ProductCode.Contains(upper, StringComparison.Ordinal)
                || DiacriticsRemover.ToUnaccentedLowercase(group.ProductName).Contains(unaccented, StringComparison.Ordinal)),
        ];
    }

    private async Task<string> CategoryNameAsync(long categoryId, ReportPeriod period, CancellationToken cancellationToken) =>
        await queries.FindCategoryNameAsync(CurrentBusinessLine, categoryId, period.End, cancellationToken)
        ?? throw CategoryErrors.NotFound();

    private ReportPeriod PeriodOf(DateOnly from, DateOnly to) =>
        ReportPeriod.Create(from, to, VietnamClock.DateOf(timeProvider.GetUtcNow()));
}
