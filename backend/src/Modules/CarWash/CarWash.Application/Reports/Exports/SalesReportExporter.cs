using System.Globalization;
using CarWash.Application.Common;

namespace CarWash.Application.Reports.Exports;

/// <summary>
/// Thời gian của báo cáo doanh thu và có hiện lợi nhuận không. Bật "Hiện lợi nhuận" thì file thêm cột Giá vốn và Lợi nhuận gộp
/// như màn hình (mục 10.5).
/// </summary>
public sealed record SalesExportFilter(DateOnly From, DateOnly To, bool IsProfitShown);

/// <summary>
/// Xuất báo cáo doanh thu 3 cấp (F33; mục 10.3–10.5). Số liệu lấy từ cùng chỗ với M15–M17 nên file khớp màn hình cùng bộ lọc.
/// File luôn có mọi dòng, không chỉ trang đang xem (mục 10.1).
/// </summary>
public sealed class SalesReportExporter(SalesReportService reportService, ExportStamps stamps)
{
    private const string RevenueNote = "Đã phân bổ giảm giá cả đơn. Không gồm hoá đơn đã huỷ.";
    private const string MissingCostNote = "Có hàng chưa có giá vốn: lợi nhuận gộp của hàng đó chưa đúng.";
    private const string DirectRowName = "Trực tiếp";

    public async Task<ExportDocument> CategoriesAsync(SalesExportFilter filter, string createdByName, CancellationToken cancellationToken)
    {
        var stamp = await stamps.CreateAsync(createdByName, cancellationToken);
        var report = await reportService.GetCategoryReportAsync(filter.From, filter.To, cancellationToken);

        var rows = CategoryExportRows(report.Rows)
            .Select(row => FigureRow(filter, [row.Name], row.Figures.Quantity, row.Figures.NetRevenue, row.Figures.CostAmount, row.Figures.GrossProfit));
        var table = new ExportTable(
            FigureColumns(filter, [new("Danh mục", ExportColumnTypes.Text)]),
            FigureRow(filter, [CountLabel("Số danh mục", report.CategoryCount)], report.Quantity, report.NetRevenue, report.CostAmount, report.GrossProfit),
            [.. rows],
            Notes(filter, report.HasMissingCost));
        return Document($"DoanhThuDanhMuc_{FileDates(report.From, report.To)}", "Doanh thu theo danh mục", stamp, [ExportStamp.PeriodLine(report.From, report.To)], table);
    }

    /// <summary>
    /// Dòng của file M15: danh mục có con thì thay dòng cha bằng các con và dòng "Trực tiếp", tên dạng "Nhớt > Nhớt hộp",
    /// để mỗi phần doanh thu chỉ ở một dòng và cộng cột ra đúng dòng tổng (mục 10.5).
    /// </summary>
    public static List<(string Name, CategoryReportRow Figures)> CategoryExportRows(IReadOnlyList<CategoryReportRow> parents) =>
        [.. parents.SelectMany(parent => parent.Children.Count == 0
            ? [(parent.Name, parent)]
            : parent.Children.Select(child => ($"{parent.Name} > {(child.IsDirect ? DirectRowName : child.Name)}", child)))];

    /// <param name="categoryId">Danh mục lúc bán như M16; trống là "Tất cả".</param>
    /// <param name="search">Mã hoặc tên hàng như M16.</param>
    public async Task<ExportDocument> ProductsAsync(
        SalesExportFilter filter,
        long? categoryId,
        long? parentCategoryId,
        string? search,
        string createdByName,
        CancellationToken cancellationToken)
    {
        var stamp = await stamps.CreateAsync(createdByName, cancellationToken);
        var report = await reportService.GetProductReportAsync(filter.From, filter.To, categoryId, parentCategoryId, search, cancellationToken);

        var filterLines = new List<string> { ExportStamp.PeriodLine(report.From, report.To) };
        if (report.CategoryName is { } categoryName)
        {
            filterLines.Add($"Danh mục: {categoryName}");
        }

        if (report.IsFiltered)
        {
            filterLines.Add($"Tìm: {search}");
        }

        var table = new ExportTable(
            FigureColumns(filter, [new("Mã hàng", ExportColumnTypes.Text), new("Tên hàng", ExportColumnTypes.Text)]),
            FigureRow(filter, [CountLabel("Số mặt hàng", report.ProductCount), null], report.Quantity, report.NetRevenue, report.CostAmount, report.GrossProfit),
            [.. report.Rows.Select(row => FigureRow(filter, [row.ProductCode, row.ProductName], row.Quantity, row.NetRevenue, row.CostAmount, row.GrossProfit))],
            Notes(filter, report.HasMissingCost));
        return Document($"DoanhThuHangHoa_{FileDates(report.From, report.To)}", "Doanh thu theo hàng hoá", stamp, filterLines, table);
    }

    /// <param name="categoryId">Đi từ M15: danh mục lúc bán.</param>
    /// <param name="sort">Cột sắp xếp như M17, là <see cref="ProductInvoiceSorts"/>.</param>
    /// <param name="direction">Chiều sắp xếp, là <see cref="SortDirections"/>.</param>
    public async Task<ExportDocument> ProductInvoicesAsync(
        SalesExportFilter filter,
        long productId,
        long? categoryId,
        long? parentCategoryId,
        string sort,
        string direction,
        string createdByName,
        CancellationToken cancellationToken)
    {
        var stamp = await stamps.CreateAsync(createdByName, cancellationToken);
        var invoiceFilter = new ProductInvoiceFilter(productId, filter.From, filter.To, categoryId, parentCategoryId, sort, direction, PageRequest.All);
        var report = await reportService.ListProductInvoicesAsync(invoiceFilter, cancellationToken);

        var filterLines = new List<string> { ExportStamp.PeriodLine(report.From, report.To), $"Hàng hoá: {report.ProductName}" };
        if (report.CategoryName is { } categoryName)
        {
            filterLines.Add($"Danh mục: {categoryName}");
        }

        var totals = report.Totals;
        var table = new ExportTable(
            InvoiceColumns(filter),
            InvoiceRow(filter, CountLabel("Số hoá đơn", totals.InvoiceCount), null, totals.Quantity, totals.ListAmount, totals.NetRevenue, totals.Difference, totals.CostAmount, totals.GrossProfit),
            [.. report.Items.Select(row => InvoiceRow(filter, row.InvoiceCode, row.CompletedAt, row.Quantity, row.ListAmount, row.NetRevenue, row.Difference, row.CostAmount, row.GrossProfit))],
            Notes(filter, totals.HasMissingCost));
        return Document(
            $"HoaDonTheoHang_{report.ProductCode}_{FileDates(report.From, report.To)}",
            "Hoá đơn chứa một hàng hoá",
            stamp,
            filterLines,
            table);
    }

    private static ExportDocument Document(string fileName, string title, ExportStamp stamp, List<string> filterLines, ExportTable table) =>
        new(fileName, stamp.ShopName, title, [.. filterLines, stamp.CreatedLine], IsLandscape: false, [new ExportSection(title, [table])]);

    private static List<ExportColumn> FigureColumns(SalesExportFilter filter, List<ExportColumn> labelColumns)
    {
        labelColumns.Add(new("SL bán", ExportColumnTypes.Number));
        labelColumns.Add(new("Doanh thu thuần", ExportColumnTypes.Money));
        return WithProfitColumns(filter, labelColumns);
    }

    private static List<object?> FigureRow(SalesExportFilter filter, List<object?> labels, decimal quantity, long netRevenue, long costAmount, long grossProfit)
    {
        labels.Add(quantity);
        labels.Add(netRevenue);
        return WithProfitCells(filter, labels, costAmount, grossProfit);
    }

    private static List<ExportColumn> InvoiceColumns(SalesExportFilter filter) => WithProfitColumns(
        filter,
        [
            new("Mã hoá đơn", ExportColumnTypes.Text),
            new("Thời gian", ExportColumnTypes.DateTime),
            new("SL", ExportColumnTypes.Number),
            new("Giá trị niêm yết", ExportColumnTypes.Money),
            new("Doanh thu thuần", ExportColumnTypes.Money),
            new("Chênh lệch", ExportColumnTypes.Money),
        ]);

    private static List<object?> InvoiceRow(
        SalesExportFilter filter,
        string label,
        DateTimeOffset? completedAt,
        decimal quantity,
        long listAmount,
        long netRevenue,
        long difference,
        long costAmount,
        long grossProfit) =>
        WithProfitCells(filter, [label, completedAt, quantity, listAmount, netRevenue, difference], costAmount, grossProfit);

    private static List<ExportColumn> WithProfitColumns(SalesExportFilter filter, List<ExportColumn> columns)
    {
        if (filter.IsProfitShown)
        {
            columns.Add(new("Giá vốn", ExportColumnTypes.Money));
            columns.Add(new("Lợi nhuận gộp", ExportColumnTypes.Money));
        }

        return columns;
    }

    private static List<object?> WithProfitCells(SalesExportFilter filter, List<object?> cells, long costAmount, long grossProfit)
    {
        if (filter.IsProfitShown)
        {
            cells.Add(costAmount);
            cells.Add(grossProfit);
        }

        return cells;
    }

    private static List<string> Notes(SalesExportFilter filter, bool hasMissingCost) =>
        filter.IsProfitShown && hasMissingCost ? [RevenueNote, MissingCostNote] : [RevenueNote];

    private static string CountLabel(string label, int count) => string.Create(CultureInfo.InvariantCulture, $"{label}: {count}");

    private static string FileDates(DateOnly from, DateOnly to) => $"{ExportStamp.FileDate(from)}_{ExportStamp.FileDate(to)}";
}
