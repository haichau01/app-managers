namespace CarWash.Domain.Receivables;

/// <summary>Cách trừ số tiền thu nợ vào hoá đơn, người dùng chọn ở M22 (T14, tài liệu 1.10).</summary>
public enum AllocationMode
{
    OldestFirst,
    SingleInvoice,
}
