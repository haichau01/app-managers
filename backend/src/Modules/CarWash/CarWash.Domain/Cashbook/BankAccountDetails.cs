using AppManagers.Shared.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Các ô của form tài khoản ở M13, đã chuẩn hoá. Tên gợi nhớ bắt buộc; tên ngân hàng, số tài khoản không bắt buộc.</summary>
public sealed record BankAccountDetails
{
    private BankAccountDetails(string name, string? bankName, string? accountNumber)
    {
        Name = name;
        BankName = bankName;
        AccountNumber = accountNumber;
    }

    public string Name { get; }

    public string? BankName { get; }

    public string? AccountNumber { get; }

    public static BankAccountDetails Create(string name, string? bankName, string? accountNumber)
    {
        var validName = NameRules.RequireName(name, Fund.MaxNameLength, "Tên gợi nhớ");
        var validBankName = NameRules.Normalize(bankName);
        var validAccountNumber = NameRules.Normalize(accountNumber);
        if (validBankName.Length > Fund.MaxBankNameLength || validAccountNumber.Length > Fund.MaxAccountNumberLength)
        {
            throw CashbookErrors.InvalidBankDetails();
        }

        return new BankAccountDetails(validName, EmptyToNull(validBankName), EmptyToNull(validAccountNumber));
    }

    private static string? EmptyToNull(string text) => text.Length == 0 ? null : text;
}
