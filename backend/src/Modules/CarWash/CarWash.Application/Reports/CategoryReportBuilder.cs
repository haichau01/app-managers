namespace CarWash.Application.Reports;

/// <summary>
/// Dựng cây M15 từ các nhóm (danh mục, danh mục cha) lúc bán. Danh mục cha = bán trực tiếp ở cha + các con; dòng tổng chỉ cộng
/// danh mục cha (NT15). Gộp theo mã lưu trong dòng hàng nên chuyển con sang cha khác không đổi báo cáo kỳ trước.
/// </summary>
public static class CategoryReportBuilder
{
    public static IReadOnlyList<CategoryReportRow> Build(IReadOnlyList<CategorySalesGroup> groups) =>
    [
        .. groups
            .GroupBy(group => group.ParentCategoryId ?? group.CategoryId)
            .Select(TopRow)
            .OrderByDescending(row => row.NetRevenue)
            .ThenBy(row => row.Name, StringComparer.CurrentCulture),
    ];

    private static CategoryReportRow TopRow(IGrouping<long, CategorySalesGroup> family)
    {
        var direct = family.Where(group => group.ParentCategoryId is null).ToList();
        var children = family.Where(group => group.ParentCategoryId is not null).ToList();
        var total = family.Aggregate(SoldAmounts.Zero, (sum, group) => sum.Add(group.Amounts));

        // 6.1 quy tắc 21: tên là tên ở lần bán cuối trong kỳ, dù bán trực tiếp ở cha hay qua con
        var latest = family.MaxBy(group => group.LastSoldAt)!;
        var name = latest.ParentCategoryId is null ? latest.CategoryName : latest.ParentCategoryName!;

        var childRows = children.Count == 0
            ? []
            : ChildRows(family.Key, direct, children);
        return Row(family.Key, name, isDirect: false, total, childRows);
    }

    private static List<CategoryReportRow> ChildRows(
        long parentId,
        List<CategorySalesGroup> direct,
        List<CategorySalesGroup> children)
    {
        var rows = children
            .Select(child => Row(child.CategoryId, child.CategoryName, isDirect: false, child.Amounts, []))
            .OrderByDescending(row => row.NetRevenue)
            .ThenBy(row => row.Name, StringComparer.CurrentCulture)
            .ToList();
        if (direct.Count > 0)
        {
            var directAmounts = direct.Aggregate(SoldAmounts.Zero, (sum, group) => sum.Add(group.Amounts));
            rows.Add(Row(parentId, direct[0].CategoryName, isDirect: true, directAmounts, []));
        }

        return rows;
    }

    private static CategoryReportRow Row(long categoryId, string name, bool isDirect, SoldAmounts amounts, IReadOnlyList<CategoryReportRow> children) =>
        new(categoryId, name, isDirect, amounts.Quantity, amounts.NetRevenue, amounts.CostAmount, amounts.GrossProfit, amounts.HasMissingCost, children);
}
