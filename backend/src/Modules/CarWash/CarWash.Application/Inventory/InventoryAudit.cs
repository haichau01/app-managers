namespace CarWash.Application.Inventory;

/// <summary>Tên việc nhật ký về kho (docs/design/glossary.md; mục 11.5).</summary>
internal static class InventoryAudit
{
    public const string StockDocumentsTable = "stock_documents";

    public const string CreateStockDocumentAction = "CREATE_STOCK_DOCUMENT";
    public const string CancelStockDocumentAction = "CANCEL_STOCK_DOCUMENT";
}
