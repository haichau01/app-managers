namespace CarWash.Domain.Sales;

/// <summary>Khoản thanh toán của đơn (mục 9.3, khoan_thanh_toan). Chỉ thêm.</summary>
public sealed class Payment
{
    private Payment()
    {
    }

    public long Id { get; private set; }

    public long OrderId { get; private set; }

    public long PaymentMethodId { get; private set; }

    public long FundId { get; private set; }

    public string PaymentMethodName { get; private set; } = null!;

    public long Amount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <param name="amountKept">Số thực giữ lại, đã trừ tiền thối (9.3).</param>
    internal static Payment Create(PaymentPart part, long amountKept, DateTimeOffset now) => new()
    {
        PaymentMethodId = part.PaymentMethodId,
        FundId = part.FundId,
        PaymentMethodName = part.PaymentMethodName,
        Amount = amountKept,
        CreatedAt = now,
    };
}
