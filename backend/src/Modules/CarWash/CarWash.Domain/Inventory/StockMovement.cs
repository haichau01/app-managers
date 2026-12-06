namespace CarWash.Domain.Inventory;

/// <summary>Biến động kho (mục 9.3, bien_dong_kho). Chỉ thêm, không sửa, không xoá; tồn luôn bằng tổng biến động.</summary>
public sealed class StockMovement
{
    private StockMovement()
    {
    }

    public long Id { get; private set; }

    public long ProductId { get; private set; }

    public StockMovementKind Kind { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal UnitCostPrice { get; private set; }

    public decimal StockQuantityAfter { get; private set; }

    public decimal CostPriceAfter { get; private set; }

    public long? OrderId { get; private set; }

    public long? StockDocumentId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    internal static StockMovement Create(
        long productId,
        StockMovementKind kind,
        decimal quantity,
        decimal unitCostPrice,
        decimal stockQuantityAfter,
        decimal costPriceAfter,
        long? orderId,
        long? stockDocumentId,
        DateTimeOffset now) =>
        new()
        {
            ProductId = productId,
            Kind = kind,
            Quantity = quantity,
            UnitCostPrice = unitCostPrice,
            StockQuantityAfter = stockQuantityAfter,
            CostPriceAfter = costPriceAfter,
            OrderId = orderId,
            StockDocumentId = stockDocumentId,
            CreatedAt = now,
        };
}
