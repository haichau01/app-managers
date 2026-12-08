using CarWash.Application.Reports;

namespace AppManagers.UnitTests.CarWash.Reports;

/// <summary>Cây báo cáo M15 (NT15; 6.1 quy tắc 21).</summary>
public sealed class CategoryReportBuilderTests
{
    private const long OilId = 1;
    private const long BoxedOilId = 2;
    private const long WashId = 3;

    private static readonly DateTimeOffset Morning = new(2026, 12, 1, 2, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Afternoon = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ParentSumsDirectSalesAndChildrenWithADirectRow()
    {
        var groups = new[]
        {
            Group(OilId, "Nhớt", null, null, Morning, 100_000),
            Group(BoxedOilId, "Nhớt hộp", OilId, "Nhớt", Afternoon, 50_000),
            Group(WashId, "Rửa xe", null, null, Morning, 85_714),
        };

        var rows = CategoryReportBuilder.Build(groups);

        Assert.Equal(2, rows.Count);
        var oil = rows[0];
        Assert.Equal(150_000, oil.NetRevenue);
        Assert.Equal(["Nhớt hộp", "Nhớt"], oil.Children.Select(child => child.Name));
        Assert.True(oil.Children[1].IsDirect);
        Assert.Empty(rows[1].Children);
    }

    // Không bán trực tiếp ở cha: không có dòng "Trực tiếp"
    [Fact]
    public void ParentWithOnlyChildSalesHasNoDirectRow()
    {
        var rows = CategoryReportBuilder.Build([Group(BoxedOilId, "Nhớt hộp", OilId, "Nhớt", Morning, 50_000)]);

        var oil = Assert.Single(rows);
        Assert.Equal(OilId, oil.CategoryId);
        Assert.DoesNotContain(oil.Children, child => child.IsDirect);
    }

    // Quy tắc 21: tên là tên ở lần bán cuối trong kỳ, kể cả khi lần đó bán qua danh mục con
    [Fact]
    public void ParentNameComesFromTheLatestSale()
    {
        var groups = new[]
        {
            Group(OilId, "Nhớt cũ", null, null, Morning, 100_000),
            Group(BoxedOilId, "Nhớt hộp", OilId, "Nhớt mới", Afternoon, 50_000),
        };

        var oil = Assert.Single(CategoryReportBuilder.Build(groups));

        Assert.Equal("Nhớt mới", oil.Name);
    }

    private static CategorySalesGroup Group(long categoryId, string name, long? parentId, string? parentName, DateTimeOffset soldAt, long netRevenue) =>
        new(categoryId, name, parentId, parentName, soldAt, new SoldAmounts(1, netRevenue, 0, false));
}
