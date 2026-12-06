namespace CarWash.Application.Cashbook;

/// <summary>Một quỹ ở M13 cho chủ tiệm. Loại là <see cref="FundKinds"/>. Số dư theo kỳ ở <see cref="CashbookBalances"/>.</summary>
public sealed record FundSummary(
    long Id,
    string Name,
    string Kind,
    string? BankName,
    string? AccountNumber,
    bool IsDefault,
    bool IsActive,
    long OpeningBalance,
    DateOnly StartDate);
