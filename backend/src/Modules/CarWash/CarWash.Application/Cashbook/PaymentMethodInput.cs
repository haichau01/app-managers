namespace CarWash.Application.Cashbook;

/// <summary>Các ô của form hình thức thanh toán ở M20. Loại là <see cref="PaymentMethodKinds"/>, Api đã kiểm tra.</summary>
public sealed record PaymentMethodInput(string Name, string Kind, long? DefaultFundId);
