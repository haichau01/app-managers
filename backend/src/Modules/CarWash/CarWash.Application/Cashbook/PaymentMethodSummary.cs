namespace CarWash.Application.Cashbook;

/// <summary>
/// Một hình thức thanh toán ở M20. Loại là <see cref="PaymentMethodKinds"/>. Tài khoản nhận tiền trống nghĩa là
/// tài khoản mặc định lúc thu (mục 9.3).
/// </summary>
public sealed record PaymentMethodSummary(
    long Id,
    string Name,
    string Kind,
    long? DefaultFundId,
    int SortOrder,
    bool IsActive,
    bool HasPayments);
