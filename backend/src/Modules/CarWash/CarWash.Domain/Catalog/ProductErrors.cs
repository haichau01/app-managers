using AppManagers.Shared.Common;

namespace CarWash.Domain.Catalog;

/// <summary>Mã lỗi hàng hoá (docs/design/glossary.md), câu báo theo mục 5.2 và M11.</summary>
public static class ProductErrors
{
    public const string NotFoundCode = "PRODUCT_NOT_FOUND";
    public const string InvalidPriceCode = "INVALID_PRICE";
    public const string InvalidDiscountCode = "INVALID_DISCOUNT";
    public const string InvalidUnitCode = "INVALID_UNIT";
    public const string HasSalesCode = "PRODUCT_HAS_SALES";
    public const string StockNotEmptyCode = "STOCK_NOT_EMPTY";
    public const string StillInStockCode = "PRODUCT_STILL_IN_STOCK";

    public static BusinessRuleException StockNotEmpty() =>
        new(BusinessRuleKind.Conflict, StockNotEmptyCode, "Chỉ tắt theo dõi kho khi tồn bằng 0. Hãy kiểm kho trước.");

    public static BusinessRuleException StillInStock() =>
        new(BusinessRuleKind.Conflict, StillInStockCode, "Hàng hoá còn tồn kho nên chưa xoá được. Hãy kiểm kho về 0 trước.");

    public static BusinessRuleException NotFound() =>
        new(BusinessRuleKind.NotFound, NotFoundCode, "Không có hàng hoá này. Có thể máy khác vừa xoá.");

    public static BusinessRuleException SalePriceOutOfRange() =>
        new(BusinessRuleKind.Invalid, InvalidPriceCode, "Giá bán phải là số nguyên từ 0 đến 999.999.999.");

    public static BusinessRuleException InvalidCostPrice() =>
        new(BusinessRuleKind.Invalid, InvalidPriceCode, "Giá vốn phải từ 0, tối đa 4 số lẻ.");

    public static BusinessRuleException DiscountAmountOutOfRange() =>
        new(BusinessRuleKind.Invalid, InvalidDiscountCode, "Giảm giá VNĐ phải từ 0 đến giá bán.");

    public static BusinessRuleException DiscountPercentOutOfRange() =>
        new(BusinessRuleKind.Invalid, InvalidDiscountCode, "Giảm giá % phải từ 0 đến 100, tối đa 2 số lẻ.");

    public static BusinessRuleException UnknownDiscountType() =>
        new(BusinessRuleKind.Invalid, InvalidDiscountCode, "Chọn giảm giá theo VNĐ hoặc %.");

    public static BusinessRuleException UnitTooLong(int maxLength) =>
        new(BusinessRuleKind.Invalid, InvalidUnitCode, $"Đơn vị tối đa {maxLength} ký tự.");

    public static BusinessRuleException HasSales() =>
        new(BusinessRuleKind.Conflict, HasSalesCode, "Hàng hoá đã có trong đơn hoặc phiếu kho nên không xoá được, chỉ ngừng bán được.");
}
