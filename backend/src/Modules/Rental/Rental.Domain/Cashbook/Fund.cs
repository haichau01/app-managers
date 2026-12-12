using AppManagers.Shared.Common;
using Rental.Domain.Common;

namespace Rental.Domain.Cashbook;

/// <summary>Quỹ của một khu (mục 17.9, quy_khu), không liên quan quỹ rửa xe (R-Q3). Số dư không lưu, tính từ giao dịch.</summary>
public sealed class Fund
{
    public const int MaxNameLength = 50;
    public const int MaxBankNameLength = 100;
    public const int MaxAccountNumberLength = 30;

    /// <summary>Tiền gửi qua JSON phải nằm trong số nguyên an toàn của JavaScript; cùng giới hạn với sổ quỹ rửa xe (T42).</summary>
    public const long MaxAmount = 999_999_999_999;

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
        IsActive = true,
        CreatedAt = now,
        UpdatedAt = now,
    };

    /// <summary>Tài khoản ngân hàng riêng của khu (R-Q2), số dư ban đầu nhập bằng <see cref="SetOpening"/>.</summary>
    public static Fund CreateBankAccount(
        long propertyId, string name, string? bankName, string? accountNumber, DateOnly startDate, DateTimeOffset now)
    {
        var fund = new Fund { PropertyId = propertyId, Kind = FundKind.BankAccount, StartDate = startDate, CreatedAt = now };
        fund.UpdateBankAccount(name, bankName, accountNumber, isActive: true, now);
        return fund;
    }

    public long Id { get; private set; }

    public long PropertyId { get; private set; }

    public string Name { get; private set; } = null!;

    public FundKind Kind { get; private set; }

    public string? BankName { get; private set; }

    public string? AccountNumber { get; private set; }

    public long OpeningBalance { get; private set; }

    public DateOnly StartDate { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsBankAccount => Kind == FundKind.BankAccount;

    public void UpdateBankAccount(string name, string? bankName, string? accountNumber, bool isActive, DateTimeOffset now)
    {
        // Quỹ tiền mặt luôn có và luôn dùng: gọi nhầm là lỗi lập trình
        if (!IsBankAccount)
        {
            throw new InvalidOperationException("Chỉ tài khoản ngân hàng mới đổi tên hay ngừng dùng được.");
        }

        Name = NameRules.RequireName(name, MaxNameLength, "Tên tài khoản");
        BankName = NameRules.OptionalName(bankName, MaxBankNameLength, "Tên ngân hàng");
        AccountNumber = NameRules.OptionalName(accountNumber, MaxAccountNumberLength, "Số tài khoản");
        IsActive = isActive;
        UpdatedAt = now;
    }

    /// <summary>
    /// Số dư ban đầu cho phép âm. Ngày bắt đầu không ở tương lai và không sau giao dịch đầu tiên, để không giao dịch nào nằm
    /// trước ngày bắt đầu (6.1 quy tắc 16).
    /// </summary>
    /// <param name="firstEntryDate">Ngày theo giờ Việt Nam của giao dịch đầu tiên, tính cả phiếu đã huỷ; null nếu chưa có.</param>
    public void SetOpening(long openingBalance, DateOnly startDate, DateOnly? firstEntryDate, DateTimeOffset now)
    {
        if (openingBalance is > MaxAmount or < -MaxAmount)
        {
            throw CashbookErrors.InvalidOpeningBalance();
        }

        if (startDate > VietnamClock.DateOf(now) || startDate > firstEntryDate)
        {
            throw CashbookErrors.InvalidStartDate();
        }

        OpeningBalance = openingBalance;
        StartDate = startDate;
        UpdatedAt = now;
    }
}
