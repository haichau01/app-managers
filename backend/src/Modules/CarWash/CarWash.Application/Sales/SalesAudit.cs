namespace CarWash.Application.Sales;

/// <summary>Tên việc nhật ký về đơn hàng (docs/design/glossary.md).</summary>
internal static class SalesAudit
{
    public const string OrdersTable = "orders";

    public const string CancelDraftAction = "CANCEL_DRAFT_ORDER";
    public const string CancelInvoiceAction = "CANCEL_INVOICE";
    public const string TrashInvoiceAction = "TRASH_INVOICE";
    public const string RestoreInvoiceAction = "RESTORE_INVOICE";
    public const string RecreateInvoiceAction = "RECREATE_INVOICE";
    public const string RecordDebtAction = "RECORD_DEBT";
    public const string OfflinePriceDiffersAction = "OFFLINE_PRICE_DIFFERS";
    public const string PendingOrdersTable = "pending_orders";
    public const string RecordPendingOrderAction = "RECORD_PENDING_ORDER";
    public const string DiscardPendingOrderAction = "DISCARD_PENDING_ORDER";
}
