using AppManagers.Shared.Common;

namespace CarWash.Domain.Catalog;

/// <summary>
/// Các trường chủ tiệm nhập ở form M11, đã kiểm tra theo bảng mục 5.2. Tạo qua <see cref="Create"/> nên luôn hợp lệ.
/// </summary>
public sealed record ProductDetails
{
    public const int MaxNameLength = 100;
    public const int MaxUnitLength = 20;

    // Cột cost_price là decimal(15,4): tối đa 11 chữ số phần nguyên, 4 số lẻ (mục 9.3)
    public const decimal MaxCostPrice = 99_999_999_999.9999m;
    private const decimal FourDecimalPlacesScale = 10_000m;

    private const string NameDescription = "Tên sản phẩm";

    private ProductDetails()
    {
    }

    public long CategoryId { get; private init; }

    public string Name { get; private init; } = null!;

    public long SalePrice { get; private init; }

    /// <summary>Trống là không giảm. Luôn trống khi <see cref="RequiresPriceAtSale"/> bật (T34).</summary>
    public ProductDiscount? Discount { get; private init; }

    public string? Unit { get; private init; }

    public bool AllowsFractionalQuantity { get; private init; }

    public bool RequiresPriceAtSale { get; private init; }

    /// <summary>Giá vốn một đơn vị của hàng không theo dõi kho (M11).</summary>
    public decimal CostPrice { get; private init; }

    public static ProductDetails Create(
        long categoryId,
        string name,
        long salePrice,
        ProductDiscount? discount,
        string? unit,
        bool allowsFractionalQuantity,
        bool requiresPriceAtSale,
        decimal costPrice)
    {
        var keptDiscount = KeptDiscount(discount, requiresPriceAtSale);
        ProductPricing.RequireValidPrice(salePrice, keptDiscount);
        RequireValidCostPrice(costPrice);

        return new ProductDetails
        {
            CategoryId = categoryId,
            Name = NameRules.RequireName(name, MaxNameLength, NameDescription),
            SalePrice = salePrice,
            Discount = keptDiscount,
            Unit = ValidUnit(unit),
            AllowsFractionalQuantity = allowsFractionalQuantity,
            RequiresPriceAtSale = requiresPriceAtSale,
            CostPrice = costPrice,
        };
    }

    private static ProductDiscount? KeptDiscount(ProductDiscount? discount, bool requiresPriceAtSale)
    {
        // T34: nhập giá khi bán thì giảm giá mặc định bị xoá, kể cả khi form còn gửi lên
        if (requiresPriceAtSale)
        {
            return null;
        }

        // T38: giảm 0 coi như không giảm, để dòng đơn không ghi "Giảm 0đ"
        return discount is { IsZero: true } ? null : discount;
    }

    private static void RequireValidCostPrice(decimal costPrice)
    {
        var hasMoreThanFourDecimals = costPrice * FourDecimalPlacesScale % 1 != 0;
        if (costPrice < 0 || costPrice > MaxCostPrice || hasMoreThanFourDecimals)
        {
            throw ProductErrors.InvalidCostPrice();
        }
    }

    // Đơn vị không bắt buộc: trống thành không có. Chuẩn hoá như tên để "lít" gõ từ máy nào cũng là một
    private static string? ValidUnit(string? unit)
    {
        var normalized = NameRules.Normalize(unit);
        if (normalized.Length == 0)
        {
            return null;
        }

        if (normalized.Length > MaxUnitLength)
        {
            throw ProductErrors.UnitTooLong(MaxUnitLength);
        }

        return normalized;
    }
}
