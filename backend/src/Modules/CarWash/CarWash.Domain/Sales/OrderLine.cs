using AppManagers.Shared.Common;

namespace CarWash.Domain.Sales;

/// <summary>Dòng đơn hàng (mục 9.3, dong_don_hang). Tên, mã, danh mục là bản sao lúc bán.</summary>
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

    /// <summary>Giảm giá dòng như người dùng đã nhập, dựng lại từ các cột.</summary>
    public LineDiscount? Discount => DiscountType switch
    {
        null => null,
        LineDiscountType.Amount => LineDiscount.ByAmount(DiscountAmount ?? 0),
        LineDiscountType.Percent => LineDiscount.ByPercent(DiscountPercent ?? 0),
        LineDiscountType.NewPrice => LineDiscount.ByNewPrice(DiscountedPrice),
        _ => throw new InvalidOperationException($"Kiểu giảm lạ {DiscountType}."),
    };

    /// <param name="unitCostPrice">Đơn lưu tạm để 0; hoàn tất thì là giá vốn lúc hoàn tất (9.3, 6.6 quy tắc 2).</param>
    internal static OrderLine Create(int sortOrder, DraftLine line, LinePrice price, decimal unitCostPrice, DateTimeOffset now)
    {
        var orderLine = new OrderLine
        {
            SortOrder = sortOrder,
            ProductId = line.Product.ProductId,
            Quantity = line.Quantity,
            UnitPrice = line.UnitPrice,
            DiscountType = line.Discount?.Type,
            DiscountAmount = (line.Discount as AmountLineDiscount)?.Amount,
            DiscountPercent = (line.Discount as PercentLineDiscount)?.Percent,
            Note = line.Note,
            CreatedAt = now,
            UpdatedAt = now,
        };
        orderLine.ApplyProduct(line.Product, unitCostPrice);
        orderLine.ApplyPrice(price);
        return orderLine;
    }

    private void ApplyProduct(SoldProduct product, decimal unitCostPrice)
    {
        ProductCode = product.ProductCode;
        ProductName = product.ProductName;
        Unit = product.Unit;
        CategoryId = product.CategoryId;
        CategoryName = product.CategoryName;
        ParentCategoryId = product.ParentCategoryId;
        ParentCategoryName = product.ParentCategoryName;
        UnitCostPrice = unitCostPrice;
        // 6.6 quy tắc 2: giá vốn của dòng = làm tròn(số lượng × giá vốn lúc hoàn tất)
        CostAmount = MoneyRounding.ToWholeDong(Quantity * unitCostPrice);
    }

    private void ApplyPrice(LinePrice price)
    {
        DiscountedPrice = price.DiscountedPrice;
        ListAmount = price.ListAmount;
        LineAmount = price.LineAmount;
        AllocatedOrderDiscount = price.AllocatedOrderDiscount;
        NetRevenue = price.NetRevenue;
    }
}
