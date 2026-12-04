using CarWash.Domain.Common;

namespace CarWash.Domain.Catalog;

/// <summary>Sản phẩm hoặc dịch vụ (mục 9.3, san_pham). Tồn và giá vốn của hàng đang theo dõi kho chỉ đổi qua Inventory.StockLedger.</summary>
public sealed class Product
{
    private Product()
    {
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public long CategoryId { get; private set; }

    public string Name { get; private set; } = null!;

    public string UnaccentedName { get; private set; } = null!;

    public long SalePrice { get; private set; }

    public DiscountType? DiscountType { get; private set; }

    public long? DiscountAmount { get; private set; }

    public decimal? DiscountPercent { get; private set; }

    public string? Unit { get; private set; }

    public string? ImagePath { get; private set; }

    public bool AllowsFractionalQuantity { get; private set; }

    public bool RequiresPriceAtSale { get; private set; }

    public bool IsStockTracked { get; private set; }

    public DateTimeOffset? StockTrackedSince { get; private set; }

    public decimal StockQuantity { get; private set; }

    public decimal CostPrice { get; private set; }

    public ProductStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
