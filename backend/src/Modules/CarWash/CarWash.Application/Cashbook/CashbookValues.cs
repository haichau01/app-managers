using System.Diagnostics;
using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

/// <summary>Loại quỹ như API gửi (từ vựng, phần "Giá trị enum"). Api không tham chiếu Domain nên dùng chuỗi hằng.</summary>
public static class FundKinds
{
    public const string Cash = "CASH";
    public const string BankAccount = "BANK_ACCOUNT";

    public static string From(FundKind kind) => kind switch
    {
        FundKind.Cash => Cash,
        FundKind.BankAccount => BankAccount,
        _ => throw new UnreachableException($"Chưa có chuỗi cho loại quỹ {kind}."),
    };

    internal static FundKind ToDomain(string kind) => kind switch
    {
        Cash => FundKind.Cash,
        BankAccount => FundKind.BankAccount,
        _ => throw new UnreachableException($"Loại quỹ {kind} không do FundKinds.From tạo ra."),
    };
}

/// <summary>Loại hình thức thanh toán như API gửi và nhận (từ vựng, phần "Giá trị enum").</summary>
public static class PaymentMethodKinds
{
    public const string Cash = "CASH";
    public const string BankTransfer = "BANK_TRANSFER";

    public static bool IsKnown(string kind) => kind is Cash or BankTransfer;

    public static string From(PaymentMethodKind kind) => kind switch
    {
        PaymentMethodKind.Cash => Cash,
        PaymentMethodKind.BankTransfer => BankTransfer,
        _ => throw new UnreachableException($"Chưa có chuỗi cho loại hình thức {kind}."),
    };

    internal static PaymentMethodKind ToDomain(string kind) => kind switch
    {
        Cash => PaymentMethodKind.Cash,
        BankTransfer => PaymentMethodKind.BankTransfer,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Api phải kiểm tra loại bằng IsKnown trước."),
    };
}
