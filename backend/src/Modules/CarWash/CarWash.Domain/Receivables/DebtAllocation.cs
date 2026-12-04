namespace CarWash.Domain.Receivables;

/// <summary>Phần tiền của một phiếu thu nợ trừ vào một hoá đơn (mục 9.3, phan_bo_thu_no). Chỉ thêm.</summary>
public sealed class DebtAllocation
{
    private DebtAllocation()
    {
    }

    public long Id { get; private set; }

    public long DebtReceiptId { get; private set; }

    public long OrderId { get; private set; }

    public long Amount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
