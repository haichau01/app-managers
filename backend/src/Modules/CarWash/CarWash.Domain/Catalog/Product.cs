using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Catalog;

/// <summary>Sản phẩm hoặc dịch vụ (mục 9.3, san_pham). Tồn và giá vốn của hàng đang theo dõi kho chỉ đổi qua Inventory.StockLedger.</summary>
public sealed class Product
{
    public const int MaxNameLength = 100;

    private Product()
    {
    }

    /// <summary>
    /// Sản phẩm mới: chưa giảm giá, chưa có ảnh, chưa theo dõi kho (bật ở giai đoạn 3, T15).
    /// Tên không dấu tự tính từ tên (mục 9.3, ten_khong_dau).
    /// </summary>
    public static Product Create(
        string code,
        long categoryId,
        string name,
        long salePrice,
        string? unit,
        bool allowsFractionalQuantity,
        bool requiresPriceAtSale,
        ProductStatus status,
        DateTimeOffset now)
    {
        var validName = NameRules.RequireName(name, MaxNameLength, "Tên sản phẩm");
        return new Product
        {
            Code = code,
            CategoryId = categoryId,
            Name = validName,
            UnaccentedName = DiacriticsRemover.ToUnaccentedLowercase(validName),
            SalePrice = salePrice,
            Unit = unit,
            AllowsFractionalQuantity = allowsFractionalQuantity,
            RequiresPriceAtSale = requiresPriceAtSale,
            Status = status,
            CreatedAt = now,
            UpdatedAt = now,
        };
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
