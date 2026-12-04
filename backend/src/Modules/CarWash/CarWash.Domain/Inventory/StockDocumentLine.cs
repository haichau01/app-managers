namespace CarWash.Domain.Inventory;

/// <summary>Dòng phiếu kho (mục 9.3, dong_phieu_kho). Chỉ thêm.</summary>
public sealed class StockDocumentLine
{
    private StockDocumentLine()
    {
    }

    public long Id { get; private set; }

    public long StockDocumentId { get; private set; }

    public long ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal? BookQuantity { get; private set; }

    public long UnitPrice { get; private set; }

    public long LineAmount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
