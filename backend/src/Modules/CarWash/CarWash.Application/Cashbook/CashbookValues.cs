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

/// <summary>Loại giao dịch quỹ như API gửi và nhận (từ vựng, phần "Giá trị enum"), để lọc ở M12.</summary>
public static class FundEntryKinds
{
    public const string Sale = "SALE";
    public const string DebtCollection = "DEBT_COLLECTION";
    public const string Refund = "REFUND";
    public const string StockPurchase = "STOCK_PURCHASE";
    public const string OtherIn = "OTHER_IN";
    public const string OtherOut = "OTHER_OUT";
    public const string FundTransfer = "FUND_TRANSFER";

    public static bool IsKnown(string kind) => kind is Sale or DebtCollection or Refund or StockPurchase or OtherIn or OtherOut or FundTransfer;

    internal static FundEntryKind ToDomain(string kind) => kind switch
    {
        Sale => FundEntryKind.Sale,
        DebtCollection => FundEntryKind.DebtCollection,
        Refund => FundEntryKind.Refund,
        StockPurchase => FundEntryKind.StockPurchase,
        OtherIn => FundEntryKind.OtherIn,
        OtherOut => FundEntryKind.OtherOut,
        FundTransfer => FundEntryKind.FundTransfer,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Api phải kiểm tra loại bằng IsKnown trước."),
    };
}

/// <summary>Chiều tiền của giao dịch quỹ như API gửi (từ vựng, phần "Giá trị enum").</summary>
public static class FundDirections
{
    public const string In = "IN";
    public const string Out = "OUT";
}
