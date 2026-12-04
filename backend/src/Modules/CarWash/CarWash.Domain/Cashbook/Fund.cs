using CarWash.Domain.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Quỹ tiền mặt hoặc tài khoản (mục 9.3, quy). Số dư không lưu, tính từ giao dịch.</summary>
public sealed class Fund
{
    private Fund()
    {
    }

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
