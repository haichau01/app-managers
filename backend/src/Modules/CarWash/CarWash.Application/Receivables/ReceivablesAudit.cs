namespace CarWash.Application.Receivables;

/// <summary>Tên việc nhật ký về công nợ (docs/design/glossary.md; mục 11.5).</summary>
internal static class ReceivablesAudit
{
    public const string DebtReceiptsTable = "debt_receipts";

    public const string CreateDebtReceiptAction = "CREATE_DEBT_RECEIPT";
    public const string CancelDebtReceiptAction = "CANCEL_DEBT_RECEIPT";
}
