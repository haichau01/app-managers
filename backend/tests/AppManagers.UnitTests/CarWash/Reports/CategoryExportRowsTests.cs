using CarWash.Application.Reports;
using CarWash.Application.Reports.Exports;

namespace AppManagers.UnitTests.CarWash.Reports;

/// <summary>Dòng của file xuất M15 (mục 10.5): mỗi phần doanh thu chỉ có ở một dòng, cộng cột ra đúng dòng tổng.</summary>
public sealed class CategoryExportRowsTests
{
    [Fact]
    public void ParentWithChildrenIsReplacedByItsChildrenAndDirectRow()
    {
        var boxedOil = Row(5, "Nhớt hộp", 1_000_000);
        var directOil = Row(2, "Nhớt", 414_286) with { IsDirect = true };
        var oil = Row(2, "Nhớt", 1_414_286) with { Children = [boxedOil, directOil] };
        var carWash = Row(1, "Rửa xe", 85_714);

        var rows = SalesReportExporter.CategoryExportRows([oil, carWash]);

        Assert.Equal(["Nhớt > Nhớt hộp", "Nhớt > Trực tiếp", "Rửa xe"], rows.Select(row => row.Name));
        Assert.Equal(1_500_000, rows.Sum(row => row.Figures.NetRevenue));
    }

    private static CategoryReportRow Row(long categoryId, string name, long netRevenue) =>
        new(categoryId, name, IsDirect: false, Quantity: 1, netRevenue, CostAmount: 0, GrossProfit: netRevenue, HasMissingCost: false, Children: []);
}
