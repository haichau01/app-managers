using CarWash.Application.Common;

namespace CarWash.Application.Reports;

/// <summary>
/// Số đã bán của một nhóm dòng hàng: SL bán, doanh thu thuần, giá vốn, lợi nhuận gộp (6.1 quy tắc 20; 6.6 quy tắc 2, 3).
/// <see cref="HasMissingCost"/>: có dòng của hàng theo dõi kho mà giá vốn bằng 0, app ghi "Chưa có giá vốn".
/// </summary>
public sealed record SoldAmounts(decimal Quantity, long NetRevenue, long CostAmount, bool HasMissingCost)
{
    public static readonly SoldAmounts Zero = new(0, 0, 0, false);

    public long GrossProfit => NetRevenue - CostAmount;

    public SoldAmounts Add(SoldAmounts other) => new(
        Quantity + other.Quantity,
        NetRevenue + other.NetRevenue,
        CostAmount + other.CostAmount,
        HasMissingCost || other.HasMissingCost);
}

/// <summary>
/// Dòng hàng đã bán trong kỳ, gộp theo danh mục và danh mục cha lưu lúc bán (6.1 quy tắc 21). Tên là tên ở lần bán cuối trong
/// kỳ trong nhóm; <see cref="LastSoldAt"/> để chọn tên cha khi cha có nhiều nhóm.
/// </summary>
public sealed record CategorySalesGroup(
    long CategoryId,
    string CategoryName,
    long? ParentCategoryId,
    string? ParentCategoryName,
    DateTimeOffset LastSoldAt,
    SoldAmounts Amounts);

/// <summary>
/// Một dòng ở M15. Danh mục cha có con thì có <see cref="Children"/>, kèm dòng <see cref="IsDirect"/> ("Trực tiếp") nếu có bán
/// ở chính danh mục cha.
/// </summary>
public sealed record CategoryReportRow(
    long CategoryId,
    string Name,
    bool IsDirect,
    decimal Quantity,
    long NetRevenue,
    long CostAmount,
    long GrossProfit,
    bool HasMissingCost,
    IReadOnlyList<CategoryReportRow> Children);

/// <summary>Báo cáo theo danh mục (M15, F30). Dòng tổng chỉ cộng danh mục cha (NT15); <see cref="CategoryCount"/> là số danh mục cha.</summary>
public sealed record CategoryReport(
    DateOnly From,
    DateOnly To,
    int CategoryCount,
    decimal Quantity,
    long NetRevenue,
    long CostAmount,
    long GrossProfit,
    bool HasMissingCost,
    IReadOnlyList<CategoryReportRow> Rows);

/// <summary>Một hàng hoá đã bán trong kỳ (M16). Mã, tên là bản sao ở lần bán cuối trong kỳ (6.1 quy tắc 21).</summary>
public sealed record ProductSalesGroup(long ProductId, string ProductCode, string ProductName, string? Unit, SoldAmounts Amounts);

public sealed record ProductReportRow(
    long ProductId,
    string ProductCode,
    string ProductName,
    string? Unit,
    decimal Quantity,
    long NetRevenue,
    long CostAmount,
    long GrossProfit,
    bool HasMissingCost);

/// <summary>
/// Báo cáo theo hàng hoá (M16, F31). <see cref="CategoryName"/> có khi lọc danh mục, cho đường dẫn. <see cref="IsFiltered"/> khi
/// tìm: app ghi "Tổng theo bộ lọc".
/// </summary>
public sealed record ProductReport(
    DateOnly From,
    DateOnly To,
    long? CategoryId,
    string? CategoryName,
    bool IsFiltered,
    int ProductCount,
    decimal Quantity,
    long NetRevenue,
    long CostAmount,
    long GrossProfit,
    bool HasMissingCost,
    IReadOnlyList<ProductReportRow> Rows);

/// <summary>Cột sắp xếp ở M17 như API nhận.</summary>
public static class ProductInvoiceSorts
{
    public const string CompletedAt = "COMPLETED_AT";
    public const string Quantity = "QUANTITY";
    public const string ListAmount = "LIST_AMOUNT";
    public const string NetRevenue = "NET_REVENUE";
    public const string Difference = "DIFFERENCE";
    public const string CostAmount = "COST_AMOUNT";
    public const string GrossProfit = "GROSS_PROFIT";

    public static bool IsKnown(string sort) =>
        sort is CompletedAt or Quantity or ListAmount or NetRevenue or Difference or CostAmount or GrossProfit;
}

public static class SortDirections
{
    public const string Ascending = "ASC";
    public const string Descending = "DESC";

    public static bool IsKnown(string direction) => direction is Ascending or Descending;
}

/// <summary>Bộ lọc M17: hàng hoá, danh mục lúc bán nếu đi từ M15 (danh mục cha gồm con), cột sắp xếp.</summary>
public sealed record ProductInvoiceFilter(
    long ProductId,
    DateOnly From,
    DateOnly To,
    long? CategoryId,
    long? ParentCategoryId,
    string Sort,
    string Direction,
    PageRequest Page);

/// <summary>Phần của hàng hoá đang xem trong một hoá đơn (M17, F32). Nhiều dòng cùng hàng trong một hoá đơn cộng thành một.</summary>
public sealed record ProductInvoiceRow(
    long OrderId,
    string InvoiceCode,
    DateTimeOffset CompletedAt,
    decimal Quantity,
    long ListAmount,
    long NetRevenue,
    long Difference,
    long CostAmount,
    long GrossProfit,
    bool HasMissingCost);

/// <summary>Tổng ở đầu M17 là của mọi trang (8.4).</summary>
public sealed record ProductInvoiceTotals(
    int InvoiceCount,
    decimal Quantity,
    long ListAmount,
    long NetRevenue,
    long Difference,
    long CostAmount,
    long GrossProfit,
    bool HasMissingCost);

public sealed record ProductInvoicePage(
    DateOnly From,
    DateOnly To,
    long ProductId,
    string ProductCode,
    string ProductName,
    long? CategoryId,
    string? CategoryName,
    ProductInvoiceTotals Totals,
    IReadOnlyList<ProductInvoiceRow> Items,
    int Page,
    int PageSize);
