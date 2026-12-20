namespace CarWash.Application.Receivables;

/// <summary>Tên việc nhật ký về khách hàng (docs/design/glossary.md).</summary>
internal static class CustomerAudit
{
    public const string CustomersTable = "customers";

    public const string CreateAction = "CREATE_CUSTOMER";
    public const string UpdateAction = "UPDATE_CUSTOMER";
}
