namespace CarWash.Application.Cashbook;

/// <summary>Tên việc nhật ký về quỹ và hình thức thanh toán (docs/design/glossary.md).</summary>
internal static class CashbookAudit
{
    public const string FundsTable = "funds";
    public const string PaymentMethodsTable = "payment_methods";
    public const string ExpenseTypesTable = "expense_types";
    public const string FundEntriesTable = "fund_entries";

    public const string CreateFundAction = "CREATE_FUND";
    public const string UpdateFundAction = "UPDATE_FUND";
    public const string CreatePaymentMethodAction = "CREATE_PAYMENT_METHOD";
    public const string UpdatePaymentMethodAction = "UPDATE_PAYMENT_METHOD";
    public const string CreateExpenseTypeAction = "CREATE_EXPENSE_TYPE";
    public const string UpdateExpenseTypeAction = "UPDATE_EXPENSE_TYPE";
    public const string CreateFundEntryAction = "CREATE_FUND_ENTRY";
    public const string CancelFundEntryAction = "CANCEL_FUND_ENTRY";
}
