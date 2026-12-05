namespace CarWash.Application.Cashbook;

/// <summary>Một quỹ ở M13 cho chủ tiệm. Loại là <see cref="FundKinds"/>. Chưa có số dư (giai đoạn 2).</summary>
public sealed record FundSummary(
    long Id,
    string Name,
    string Kind,
    string? BankName,
    string? AccountNumber,
    bool IsDefault,
    bool IsActive);
