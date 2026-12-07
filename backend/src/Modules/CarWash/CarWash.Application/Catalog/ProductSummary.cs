using CarWash.Domain.Catalog;

namespace CarWash.Application.Catalog;

/// <summary>
/// Một hàng hoá ở M11, đủ để hiện danh sách và điền form sửa. Có giá vốn nên chỉ chủ tiệm xem (bảng 2.2).
/// Kiểu giảm là <see cref="DiscountTypes"/> hoặc trống; trạng thái là <see cref="ProductStatuses"/>.
/// </summary>
public sealed record ProductSummary(
    long Id,
    string Code,
    long CategoryId,
    string Name,
    string UnaccentedName,
    long SalePrice,
    string? DiscountType,
    long? DiscountAmount,
    decimal? DiscountPercent,
    long DiscountedPrice,
    string? Unit,
    bool AllowsFractionalQuantity,
    bool RequiresPriceAtSale,
    decimal CostPrice,
    bool IsStockTracked,
    decimal StockQuantity,
    string Status,
    bool HasSales)
{
    internal static ProductSummary From(Product product, bool hasSales) => new(
        product.Id,
        product.Code,
        product.CategoryId,
        product.Name,
        product.UnaccentedName,
        product.SalePrice,
        DiscountTypes.From(product.DiscountType),
        product.DiscountAmount,
        product.DiscountPercent,
        ProductPricing.DiscountedPrice(product.SalePrice, product.Discount),
        product.Unit,
        product.AllowsFractionalQuantity,
        product.RequiresPriceAtSale,
        product.CostPrice,
        product.IsStockTracked,
        product.StockQuantity,
        ProductStatuses.From(product.Status),
        hasSales);
}
