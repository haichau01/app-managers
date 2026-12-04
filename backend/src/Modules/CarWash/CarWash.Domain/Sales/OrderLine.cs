namespace CarWash.Domain.Sales;

/// <summary>Dòng đơn hàng (mục 9.3, dong_don_hang). Tên, mã, thư mục là bản sao lúc bán.</summary>
public sealed class OrderLine
{
    private OrderLine()
    {
    }

    public long Id { get; private set; }

    public long OrderId { get; private set; }

    public long ProductId { get; private set; }

    public int SortOrder { get; private set; }

    public long CategoryId { get; private set; }

    public string CategoryName { get; private set; } = null!;

    public long? ParentCategoryId { get; private set; }

    public string? ParentCategoryName { get; private set; }

    public string ProductCode { get; private set; } = null!;

    public string ProductName { get; private set; } = null!;

    public string? Unit { get; private set; }

    public decimal Quantity { get; private set; }

    public long UnitPrice { get; private set; }

    public LineDiscountType? DiscountType { get; private set; }

    public long? DiscountAmount { get; private set; }

    public decimal? DiscountPercent { get; private set; }

    public long DiscountedPrice { get; private set; }

    public long ListAmount { get; private set; }

    public long LineAmount { get; private set; }

    public long AllocatedOrderDiscount { get; private set; }

    public long NetRevenue { get; private set; }

    public decimal UnitCostPrice { get; private set; }

    public long CostAmount { get; private set; }

    public string? Note { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
