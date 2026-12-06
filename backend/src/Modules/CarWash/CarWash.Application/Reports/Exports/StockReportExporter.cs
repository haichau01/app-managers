using System.Globalization;
using CarWash.Application.Common;
using CarWash.Application.Inventory;

namespace CarWash.Application.Reports.Exports;

/// <summary>Báo cáo tồn kho tại lúc xuất (mục 10.6): mọi hàng đang theo dõi kho như M23. Tổng giá trị tồn bằng tổng ở M23.</summary>
public sealed class StockReportExporter(StockViewService stockViewService, ExportStamps stamps)
{
    public async Task<ExportDocument> CreateAsync(string createdByName, CancellationToken cancellationToken)
    {
        var stamp = await stamps.CreateAsync(createdByName, cancellationToken);
        var stock = await stockViewService.ListStockAsync(new StockListFilter(Search: null, CategoryId: null, StockFilters.All, PageRequest.All), cancellationToken);

        var table = new ExportTable(
            [
                new("Mã hàng", ExportColumnTypes.Text),
                new("Tên hàng", ExportColumnTypes.Text),
                new("Đơn vị", ExportColumnTypes.Text),
                new("Tồn", ExportColumnTypes.Number),
                new("Giá vốn", ExportColumnTypes.Number),
                new("Giá trị tồn", ExportColumnTypes.Money),
            ],
            [string.Create(CultureInfo.InvariantCulture, $"Số mặt hàng: {stock.TotalCount}"), null, null, null, null, stock.TotalStockValue],
            [.. stock.Items.Select(item => (IReadOnlyList<object?>)[item.Code, item.Name, item.Unit, item.StockQuantity, item.CostPrice, item.StockValue])],
            Notes: []);
        return new ExportDocument(
            $"TonKho_{ExportStamp.FileDate(stamp.Today)}",
            stamp.ShopName,
            "Tồn kho",
            [stamp.CreatedLine],
            IsLandscape: false,
            [new ExportSection("Tồn kho", [table])]);
    }
}
