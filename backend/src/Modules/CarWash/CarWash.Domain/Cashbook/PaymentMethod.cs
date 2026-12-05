using AppManagers.Shared.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Hình thức thanh toán (mục 9.3, hinh_thuc_thanh_toan).</summary>
public sealed class PaymentMethod
{
    public const int MaxNameLength = 50;

    private PaymentMethod()
    {
    }

    /// <param name="defaultFundId">Tiền mặt luôn là quỹ tiền mặt; chuyển khoản để trống thì dùng tài khoản mặc định (mục 9.3).</param>
    public static PaymentMethod Create(string name, PaymentMethodKind kind, long? defaultFundId, int sortOrder, DateTimeOffset now) => new()
    {
        Name = ValidName(name),
        Kind = kind,
        DefaultFundId = defaultFundId,
        SortOrder = sortOrder,
        IsActive = true,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public PaymentMethodKind Kind { get; private set; }

    public long? DefaultFundId { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static string ValidName(string name) => NameRules.RequireName(name, MaxNameLength, "Tên hình thức thanh toán");

    internal void Update(string validName, PaymentMethodKind kind, long? defaultFundId, DateTimeOffset now)
    {
        Name = validName;
        Kind = kind;
        DefaultFundId = defaultFundId;
        UpdatedAt = now;
    }

    internal void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAt = now;
    }

    internal void Activate(DateTimeOffset now)
    {
        IsActive = true;
        UpdatedAt = now;
    }
}
