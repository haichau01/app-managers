using CarWash.Domain.Catalog;

namespace CarWash.Application.Catalog;

/// <summary>
/// Các ô của form M11 như API nhận, chưa kiểm tra. Kiểu giảm là <see cref="DiscountTypes"/> hoặc trống (không giảm);
/// mức giảm đi theo kiểu: VNĐ là số đồng, % là phần trăm.
/// </summary>
public sealed record ProductInput(
    long CategoryId,
    string Name,
    long SalePrice,
    string? DiscountType,
    long? DiscountAmount,
    decimal? DiscountPercent,
    string? Unit,
    bool AllowsFractionalQuantity,
    bool RequiresPriceAtSale,
    decimal CostPrice)
{
    public ProductDetails ToDetails() => ProductDetails.Create(
        CategoryId,
        Name,
        SalePrice,
        ToDiscount(),
        Unit,
        AllowsFractionalQuantity,
        RequiresPriceAtSale,
        CostPrice);

    // Chọn kiểu giảm mà thiếu mức giảm thì báo như mức giảm sai, không coi là không giảm. Kiểu lạ cũng báo mức giảm sai
    private ProductDiscount? ToDiscount() => DiscountType switch
    {
        null => null,
        DiscountTypes.Amount => ProductDiscount.ByAmount(DiscountAmount ?? throw ProductErrors.DiscountAmountOutOfRange()),
        DiscountTypes.Percent => ProductDiscount.ByPercent(DiscountPercent ?? throw ProductErrors.DiscountPercentOutOfRange()),
        _ => throw ProductErrors.UnknownDiscountType(),
    };
}
