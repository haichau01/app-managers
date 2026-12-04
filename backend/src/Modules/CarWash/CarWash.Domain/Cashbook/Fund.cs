using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Quỹ tiền mặt hoặc tài khoản (mục 9.3, quy). Số dư không lưu, tính từ giao dịch.</summary>
public sealed class Fund
{
    public const int MaxNameLength = 50;

    private Fund()
    {
    }

    /// <summary>Quỹ tiền mặt của mảng rửa xe, số dư ban đầu 0 (mục 9.5). Mỗi mảng có đúng một quỹ tiền mặt.</summary>
    public static Fund CreateCash(string name, DateOnly startDate, DateTimeOffset now) => new()
    {
        Name = NameRules.RequireName(name, MaxNameLength, "Tên quỹ"),
        Kind = FundKind.Cash,
        StartDate = startDate,
        IsActive = true,
        BusinessLine = BusinessLine.CarWash,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public FundKind Kind { get; private set; }

    public string? BankName { get; private set; }

    public string? AccountNumber { get; private set; }

    public long OpeningBalance { get; private set; }

    public DateOnly StartDate { get; private set; }

    public bool IsDefault { get; private set; }

    public bool IsActive { get; private set; }

    public BusinessLine BusinessLine { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
