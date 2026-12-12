namespace Rental.Domain.Cashbook;

/// <summary>Quỹ của một khu (mục 17.9, quy_khu), không liên quan quỹ rửa xe (R-Q3). Tài khoản ngân hàng thêm ở bước R3.</summary>
public sealed class Fund
{
    public const int MaxNameLength = 50;

    private const string CashFundName = "Tiền mặt";

    private Fund()
    {
    }

    /// <summary>Mỗi khu có đúng một quỹ tiền mặt, tạo cùng lúc với khu, số dư ban đầu 0 (R-Q2).</summary>
    public static Fund CreateCash(long propertyId, DateOnly startDate, DateTimeOffset now) => new()
    {
        PropertyId = propertyId,
        Name = CashFundName,
        Kind = FundKind.Cash,
        StartDate = startDate,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public long Id { get; private set; }

    public long PropertyId { get; private set; }

    public string Name { get; private set; } = null!;

    public FundKind Kind { get; private set; }

    public long OpeningBalance { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
