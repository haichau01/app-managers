using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Quỹ tiền mặt hoặc tài khoản (mục 9.3, quy). Số dư không lưu, tính từ giao dịch.</summary>
public sealed class Fund
{
    public const int MaxNameLength = 50;
    public const int MaxBankNameLength = 100;
    public const int MaxAccountNumberLength = 30;

    // Giới hạn kỹ thuật, không phải quy tắc của tiệm: tiền gửi qua JSON phải nằm trong số nguyên an toàn của JavaScript
    public const long MaxOpeningBalanceMagnitude = 999_999_999_999;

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

    /// <summary>
    /// Tài khoản nhận tiền (M13). Giai đoạn 2 chưa nhập số dư ban đầu: số dư 0, ngày bắt đầu là ngày tạo, nên không có
    /// giao dịch nào trước ngày bắt đầu. Kiểm tra trùng tên, tài khoản mặc định ở <see cref="CashbookSettings"/>.
    /// </summary>
    internal static Fund CreateBankAccount(BankAccountDetails details, DateOnly startDate, DateTimeOffset now) => new()
    {
        Name = details.Name,
        Kind = FundKind.BankAccount,
        BankName = details.BankName,
        AccountNumber = details.AccountNumber,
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

    public bool IsBankAccount => Kind == FundKind.BankAccount;

    internal void UpdateAccountDetails(BankAccountDetails details, DateTimeOffset now)
    {
        EnsureBankAccount();
        Name = details.Name;
        BankName = details.BankName;
        AccountNumber = details.AccountNumber;
        UpdatedAt = now;
    }

    internal void MakeDefault(DateTimeOffset now)
    {
        EnsureBankAccount();
        IsDefault = true;
        UpdatedAt = now;
    }

    internal void ClearDefault(DateTimeOffset now)
    {
        IsDefault = false;
        UpdatedAt = now;
    }

    internal void Deactivate(DateTimeOffset now)
    {
        EnsureBankAccount();
        IsActive = false;
        UpdatedAt = now;
    }

    internal void Activate(DateTimeOffset now)
    {
        IsActive = true;
        UpdatedAt = now;
    }

    /// <summary>
    /// Số dư ban đầu và ngày bắt đầu (M13, F28). Số dư là số nguyên, cho phép âm. Ngày bắt đầu không ở tương lai và không sau
    /// giao dịch đầu tiên, để không giao dịch nào nằm trước ngày bắt đầu (6.1 quy tắc 16).
    /// </summary>
    /// <param name="firstEntryDate">Ngày theo giờ Việt Nam của giao dịch đầu tiên của quỹ; trống nếu chưa có.</param>
    internal void SetOpening(long openingBalance, DateOnly startDate, DateOnly today, DateOnly? firstEntryDate, DateTimeOffset now)
    {
        if (openingBalance is > MaxOpeningBalanceMagnitude or < -MaxOpeningBalanceMagnitude)
        {
            throw CashbookErrors.InvalidOpeningBalance();
        }

        if (startDate > today || startDate > firstEntryDate)
        {
            throw CashbookErrors.InvalidStartDate();
        }

        OpeningBalance = openingBalance;
        StartDate = startDate;
        UpdatedAt = now;
    }

    // Quỹ tiền mặt luôn có và luôn dùng (9.3, 9.5): gọi nhầm là lỗi lập trình
    private void EnsureBankAccount()
    {
        if (!IsBankAccount)
        {
            throw new InvalidOperationException("Chỉ tài khoản mới sửa, đặt mặc định hay ngừng dùng được.");
        }
    }
}
