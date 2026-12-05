namespace CarWash.Domain.Sales;

/// <summary>
/// Một khoản khách trả ở M06, đã chọn quỹ nhận tiền. Khoản tiền mặt: <see cref="Amount"/> là tiền khách đưa, có thể dư
/// (quy tắc 14). Khoản khác: số tiền chuyển.
/// </summary>
public sealed record PaymentPart(long PaymentMethodId, string PaymentMethodName, long FundId, bool IsCash, long Amount);
