using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

/// <summary>Các ô của form tài khoản ở M13 như người dùng gõ.</summary>
public sealed record BankAccountInput(string Name, string? BankName, string? AccountNumber)
{
    internal BankAccountDetails ToDetails() => BankAccountDetails.Create(Name, BankName, AccountNumber);
}
