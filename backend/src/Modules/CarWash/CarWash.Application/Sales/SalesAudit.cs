namespace CarWash.Application.Sales;

/// <summary>Tên việc nhật ký về đơn hàng (.claude/glossary.md).</summary>
internal static class SalesAudit
{
    public const string OrdersTable = "orders";

    public const string CancelDraftAction = "CANCEL_DRAFT_ORDER";
    public const string CancelInvoiceAction = "CANCEL_INVOICE";
    public const string RecreateInvoiceAction = "RECREATE_INVOICE";
    public const string RecordDebtAction = "RECORD_DEBT";
}
