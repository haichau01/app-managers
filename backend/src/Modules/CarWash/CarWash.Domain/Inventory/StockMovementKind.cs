namespace CarWash.Domain.Inventory;

/// <summary>Loại biến động kho (mục 9.3, bien_dong_kho.loai).</summary>
public enum StockMovementKind
{
    Sale,
    SaleCancelled,
    Purchase,
    PurchaseCancelled,
    Stocktake,
    Opening,
}
