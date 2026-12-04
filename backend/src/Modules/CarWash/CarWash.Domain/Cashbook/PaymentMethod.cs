namespace CarWash.Domain.Cashbook;

/// <summary>Hình thức thanh toán (mục 9.3, hinh_thuc_thanh_toan).</summary>
public sealed class PaymentMethod
{
    private PaymentMethod()
    {
    }

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public PaymentMethodKind Kind { get; private set; }

    public long? DefaultFundId { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
