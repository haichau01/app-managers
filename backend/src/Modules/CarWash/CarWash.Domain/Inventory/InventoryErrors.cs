using AppManagers.Shared.Common;
using CarWash.Domain.Catalog;

namespace CarWash.Domain.Inventory;

/// <summary>Mã lỗi phiếu kho (docs/design/glossary.md), câu báo theo M24.</summary>
public static class InventoryErrors
{
    public const string EmptyDocumentCode = "EMPTY_STOCK_DOCUMENT";
    public const string DuplicateLineCode = "DUPLICATE_STOCK_LINE";
    public const string InvalidUnitPriceCode = "INVALID_STOCK_UNIT_PRICE";
    public const string NotTrackedCode = "STOCK_NOT_TRACKED";
    public const string StockChangedCode = "STOCK_CHANGED";
    public const string OpeningNotAllowedCode = "OPENING_STOCK_NOT_ALLOWED";
    public const string DocumentNotFoundCode = "STOCK_DOCUMENT_NOT_FOUND";
    public const string DocumentNotPurchaseCode = "STOCK_DOCUMENT_NOT_PURCHASE";
    public const string DocumentAlreadyCancelledCode = "STOCK_DOCUMENT_ALREADY_CANCELLED";

    /// <summary>Tên các trường kèm lỗi <see cref="StockChangedCode"/>: tồn mới, để app hiện và yêu cầu xác nhận lại (M24).</summary>
    public const string ProductIdDetail = "productId";
    public const string StockQuantityDetail = "stockQuantity";

    public static BusinessRuleException EmptyDocument() =>
        new(BusinessRuleKind.Invalid, EmptyDocumentCode, "Phiếu cần ít nhất một dòng hàng.");

    public static BusinessRuleException DuplicateLine(Product product) =>
        new(BusinessRuleKind.Invalid, DuplicateLineCode, $"\"{product.Name}\" có hai dòng trong phiếu. Hãy gộp làm một.");

    public static BusinessRuleException InvalidUnitPrice() =>
        new(BusinessRuleKind.Invalid, InvalidUnitPriceCode, $"Giá một đơn vị phải là số nguyên từ 0 đến {ProductPricing.MaxSalePrice:N0}.");

    public static BusinessRuleException NotTracked(Product product) =>
        new(BusinessRuleKind.Conflict, NotTrackedCode, $"\"{product.Name}\" chưa theo dõi tồn kho. Hãy bật ở hàng hoá trước.");

    public static BusinessRuleException StockChanged(Product product) =>
        new(
            BusinessRuleKind.Conflict,
            StockChangedCode,
            $"Tồn của \"{product.Name}\" vừa đổi. Hãy xem tồn mới rồi lưu lại.",
            new Dictionary<string, object?> { [ProductIdDetail] = product.Id, [StockQuantityDetail] = product.StockQuantity });

    public static BusinessRuleException OpeningNotAllowed(Product product) =>
        new(
            BusinessRuleKind.Conflict,
            OpeningNotAllowedCode,
            $"\"{product.Name}\" đã có tồn ban đầu hoặc phiếu nhập từ lần bật theo dõi này. Hãy dùng phiếu kiểm kho.");

    public static BusinessRuleException DocumentNotFound() =>
        new(BusinessRuleKind.NotFound, DocumentNotFoundCode, "Không có phiếu kho này.");

    public static BusinessRuleException DocumentNotPurchase() =>
        new(BusinessRuleKind.Conflict, DocumentNotPurchaseCode, "Chỉ huỷ được phiếu nhập hàng. Kiểm kho sai thì lập phiếu kiểm kho mới.");

    public static BusinessRuleException DocumentAlreadyCancelled() =>
        new(BusinessRuleKind.Conflict, DocumentAlreadyCancelledCode, "Phiếu này đã huỷ.");
}
