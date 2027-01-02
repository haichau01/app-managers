using AppManagers.Shared.Common;
using CarWash.Domain.Catalog;

namespace CarWash.Domain.Inventory;

/// <summary>
/// Nơi duy nhất đổi tồn và giá vốn của hàng theo dõi kho (mục 6.6). Mỗi lần đổi trả về đúng một biến động để lưu;
/// tồn luôn bằng tổng biến động. Số lượng truyền vào là số dương, đã kiểm tra theo mục 5.3.
/// </summary>
public static class StockLedger
{
    /// <summary>M23: giá trị tồn = làm tròn(tồn × giá vốn); tồn âm thì giá trị âm.</summary>
    public static long StockValue(decimal stockQuantity, decimal costPrice) => MoneyRounding.ToWholeDong(stockQuantity * costPrice);

    /// <summary>Quy tắc 8 (N29): tồn ban đầu là số đếm thực tế, kể cả khi đã lỡ bán; giá vốn bằng giá nhập.</summary>
    public static StockMovement Open(Product product, decimal countedQuantity, long unitPrice, long stockDocumentId, DateTimeOffset now) =>
        Apply(product, StockMovementKind.Opening, countedQuantity - product.StockQuantity, unitPrice, unitPrice, null, stockDocumentId, now);

    /// <summary>Quy tắc 1: giá vốn bình quân sau mỗi lần nhập.</summary>
    public static StockMovement Purchase(Product product, decimal quantity, long unitPrice, long stockDocumentId, DateTimeOffset now) =>
        Apply(product, StockMovementKind.Purchase, quantity, unitPrice, AverageAfterAdding(product, quantity, unitPrice), null, stockDocumentId, now);

    /// <summary>Quy tắc 7: trừ số đã nhập, bỏ phần giá nhập khỏi bình quân; không tính được thì giữ giá vốn.</summary>
    public static StockMovement CancelPurchase(Product product, decimal quantity, long unitPrice, long stockDocumentId, DateTimeOffset now)
    {
        var remaining = product.StockQuantity - quantity;
        var costPrice = product.CostPrice;
        if (remaining > 0)
        {
            var average = MoneyRounding.ToCostPrice(((product.StockQuantity * product.CostPrice) - (quantity * unitPrice)) / remaining);
            costPrice = average < 0 ? product.CostPrice : average;
        }

        return Apply(product, StockMovementKind.PurchaseCancelled, -quantity, unitPrice, costPrice, null, stockDocumentId, now);
    }

    /// <summary>Quy tắc 6: chênh lệch = thực tế − sổ, không đổi giá vốn.</summary>
    public static StockMovement Stocktake(Product product, decimal actualQuantity, long stockDocumentId, DateTimeOffset now) =>
        Apply(product, StockMovementKind.Stocktake, actualQuantity - product.StockQuantity, product.CostPrice, product.CostPrice, null, stockDocumentId, now);

    /// <summary>Quy tắc 2, 5: bán theo giá vốn hiện có; thiếu tồn vẫn bán, tồn được âm.</summary>
    public static StockMovement Sell(Product product, decimal quantity, long orderId, DateTimeOffset now) =>
        Apply(product, StockMovementKind.Sale, -quantity, product.CostPrice, product.CostPrice, orderId, null, now);

    /// <summary>Quy tắc 4: cộng lại số của biến động bán, theo giá vốn đã lưu, tính bình quân như một lần nhập.</summary>
    public static StockMovement CancelSale(Product product, decimal quantity, decimal unitCostPrice, long orderId, DateTimeOffset now) =>
        Apply(product, StockMovementKind.SaleCancelled, quantity, unitCostPrice, AverageAfterAdding(product, quantity, unitCostPrice), orderId, null, now);

    /// <summary>Bỏ hoặc ghi lại chênh lệch của phiếu kiểm kho, tồn ban đầu khi xoá, khôi phục phiếu (F54); giá vốn giữ nguyên như quy tắc 6.</summary>
    public static StockMovement Correct(Product product, StockMovementKind kind, decimal change, long stockDocumentId, DateTimeOffset now) =>
        Apply(product, kind, change, product.CostPrice, product.CostPrice, null, stockDocumentId, now);

    // Quy tắc 1: tồn cũ bằng 0 hoặc âm thì giá vốn mới bằng giá nhập
    private static decimal AverageAfterAdding(Product product, decimal quantity, decimal unitCostPrice) =>
        product.StockQuantity <= 0
            ? unitCostPrice
            : MoneyRounding.ToCostPrice(((product.StockQuantity * product.CostPrice) + (quantity * unitCostPrice)) / (product.StockQuantity + quantity));

    private static StockMovement Apply(
        Product product,
        StockMovementKind kind,
        decimal change,
        decimal unitCostPrice,
        decimal costPriceAfter,
        long? orderId,
        long? stockDocumentId,
        DateTimeOffset now)
    {
        if (!product.IsStockTracked)
        {
            throw new InvalidOperationException($"Hàng hoá {product.Id} chưa theo dõi kho; nơi gọi phải kiểm tra trước (mục 6.6 quy tắc 4).");
        }

        var stockAfter = product.StockQuantity + change;
        product.ApplyStock(stockAfter, costPriceAfter, now);
        return StockMovement.Create(product.Id, kind, change, unitCostPrice, stockAfter, costPriceAfter, orderId, stockDocumentId, now);
    }
}
