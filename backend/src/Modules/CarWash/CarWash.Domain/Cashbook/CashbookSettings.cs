namespace CarWash.Domain.Cashbook;

/// <summary>
/// Mọi quỹ và hình thức thanh toán của mảng, nạp sau khi đã khoá cài đặt quỹ. Giữ các quy tắc phải đọc bản ghi khác
/// (M13, M20): tên không trùng, tối đa một tài khoản mặc định, không ngừng dùng tài khoản mặc định hay hình thức cuối cùng.
/// </summary>
public sealed class CashbookSettings(IReadOnlyList<Fund> funds, IReadOnlyList<PaymentMethod> paymentMethods)
{
    // Tên đã qua NameRules nên cùng dạng NFC; PostgreSQL so bằng collation ICU là lớp chặn cuối
    private static readonly StringComparer NameComparer = StringComparer.OrdinalIgnoreCase;

    public bool HasPaymentMethods => paymentMethods.Count > 0;

    public bool HasBankAccounts => funds.Any(fund => fund.IsBankAccount);

    /// <summary>Trống khi tiệm chưa có dữ liệu ban đầu (mục 9.5).</summary>
    public Fund? FindCashFund() => funds.SingleOrDefault(fund => fund.Kind == FundKind.Cash);

    public Fund CashFund => funds.Single(fund => fund.Kind == FundKind.Cash);

    public Fund GetBankAccount(long fundId) =>
        funds.SingleOrDefault(fund => fund.Id == fundId && fund.IsBankAccount) ?? throw CashbookErrors.FundNotFound();

    /// <summary>Quỹ tiền mặt hoặc tài khoản.</summary>
    public Fund GetFund(long fundId) => funds.SingleOrDefault(fund => fund.Id == fundId) ?? throw CashbookErrors.FundNotFound();

    /// <inheritdoc cref="Fund.SetOpening"/>
    public void SetOpening(long fundId, long openingBalance, DateOnly startDate, DateOnly today, DateOnly? firstEntryDate, DateTimeOffset now) =>
        GetFund(fundId).SetOpening(openingBalance, startDate, today, firstEntryDate, now);

    public PaymentMethod GetPaymentMethod(long paymentMethodId) =>
        paymentMethods.SingleOrDefault(method => method.Id == paymentMethodId) ?? throw CashbookErrors.PaymentMethodNotFound();

    /// <summary>Người gọi thêm tài khoản trả về vào repository; đặt mặc định bằng <see cref="SetDefaultAccount"/> sau khi có id.</summary>
    public Fund AddBankAccount(BankAccountDetails details, DateOnly today, DateTimeOffset now)
    {
        EnsureFundNameAvailable(details.Name, exceptFundId: null);
        return Fund.CreateBankAccount(details, today, now);
    }

    public void UpdateBankAccount(long fundId, BankAccountDetails details, DateTimeOffset now)
    {
        var account = GetBankAccount(fundId);
        EnsureFundNameAvailable(details.Name, exceptFundId: account.Id);
        account.UpdateAccountDetails(details, now);
    }

    /// <summary>
    /// Bước 1 của đặt tài khoản mặc định (F17; tối đa một mặc định, 9.3): bỏ mặc định của tài khoản khác. Người gọi lưu
    /// xuống rồi mới gọi <see cref="MakeDefaultAccount"/>, vì chỉ mục "một mặc định" kiểm tra từng dòng khi cập nhật.
    /// </summary>
    /// <returns>Có cần đặt hay không; tài khoản đã là mặc định thì không.</returns>
    public bool ReleaseDefaultFor(Fund account, DateTimeOffset now)
    {
        if (account.IsDefault)
        {
            return false;
        }

        if (!account.IsActive)
        {
            throw CashbookErrors.InvalidDefaultFund();
        }

        foreach (var other in funds.Where(fund => fund.IsDefault))
        {
            other.ClearDefault(now);
        }

        return true;
    }

    /// <summary>Bước 2, sau <see cref="ReleaseDefaultFor"/> và lưu.</summary>
    public void MakeDefaultAccount(Fund account, DateTimeOffset now)
    {
        if (funds.Any(fund => fund.IsDefault && fund != account))
        {
            throw new InvalidOperationException("Phải gọi ReleaseDefaultFor và lưu trước khi đặt tài khoản mặc định.");
        }

        account.MakeDefault(now);
    }

    /// <returns>Có đổi hay không.</returns>
    public bool DeactivateAccount(long fundId, DateTimeOffset now)
    {
        var account = GetBankAccount(fundId);
        if (!account.IsActive)
        {
            return false;
        }

        // M13: không ngừng dùng tài khoản mặc định khi chưa chọn tài khoản khác
        if (account.IsDefault)
        {
            throw CashbookErrors.DefaultFundCannotBeDeactivated();
        }

        var methodUsingAccount = paymentMethods.FirstOrDefault(method => method.IsActive && method.DefaultFundId == account.Id);
        if (methodUsingAccount is not null)
        {
            throw CashbookErrors.FundUsedByPaymentMethod(methodUsingAccount.Name);
        }

        account.Deactivate(now);
        return true;
    }

    /// <returns>Có đổi hay không.</returns>
    public bool ActivateAccount(long fundId, DateTimeOffset now)
    {
        var account = GetBankAccount(fundId);
        if (account.IsActive)
        {
            return false;
        }

        account.Activate(now);
        return true;
    }

    /// <summary>Hình thức mới đứng cuối. Người gọi thêm hình thức trả về vào repository.</summary>
    public PaymentMethod AddPaymentMethod(string name, PaymentMethodKind kind, long? bankAccountId, DateTimeOffset now)
    {
        var validName = PaymentMethod.ValidName(name);
        EnsurePaymentMethodNameAvailable(validName, exceptPaymentMethodId: null);
        var nextSortOrder = paymentMethods.Count == 0 ? 1 : paymentMethods.Max(method => method.SortOrder) + 1;
        return PaymentMethod.Create(validName, kind, DefaultFundFor(kind, bankAccountId), nextSortOrder, now);
    }

    /// <param name="hasPayments">Hình thức đã dùng để thu tiền thì không đổi loại (M20).</param>
    public void UpdatePaymentMethod(
        long paymentMethodId,
        string name,
        PaymentMethodKind kind,
        long? bankAccountId,
        bool hasPayments,
        DateTimeOffset now)
    {
        var method = GetPaymentMethod(paymentMethodId);
        var validName = PaymentMethod.ValidName(name);
        EnsurePaymentMethodNameAvailable(validName, exceptPaymentMethodId: method.Id);
        if (kind != method.Kind && hasPayments)
        {
            throw CashbookErrors.PaymentMethodKindLocked();
        }

        method.Update(validName, kind, DefaultFundFor(kind, bankAccountId), now);
    }

    /// <returns>Có đổi hay không.</returns>
    public bool DeactivatePaymentMethod(long paymentMethodId, DateTimeOffset now)
    {
        var method = GetPaymentMethod(paymentMethodId);
        if (!method.IsActive)
        {
            return false;
        }

        // M20: không ngừng dùng được hình thức cuối cùng
        if (!paymentMethods.Any(other => other.IsActive && other.Id != method.Id))
        {
            throw CashbookErrors.LastPaymentMethod();
        }

        method.Deactivate(now);
        return true;
    }

    /// <returns>Có đổi hay không.</returns>
    public bool ActivatePaymentMethod(long paymentMethodId, DateTimeOffset now)
    {
        var method = GetPaymentMethod(paymentMethodId);
        if (method.IsActive)
        {
            return false;
        }

        // Tài khoản riêng đã ngừng dùng thì bật lại hình thức sẽ thu tiền vào tài khoản ngừng dùng
        if (method.DefaultFundId is { } fundId && !funds.Single(fund => fund.Id == fundId).IsActive)
        {
            throw CashbookErrors.InvalidDefaultFund();
        }

        method.Activate(now);
        return true;
    }

    // Mục 9.3: tiền mặt luôn vào quỹ tiền mặt; chuyển khoản vào tài khoản đã chọn, để trống là tài khoản mặc định lúc thu
    private long? DefaultFundFor(PaymentMethodKind kind, long? bankAccountId)
    {
        if (kind == PaymentMethodKind.Cash)
        {
            return CashFund.Id;
        }

        if (bankAccountId is not { } id)
        {
            return null;
        }

        var account = funds.SingleOrDefault(fund => fund.Id == id && fund.IsBankAccount && fund.IsActive);
        return account?.Id ?? throw CashbookErrors.InvalidDefaultFund();
    }

    private void EnsureFundNameAvailable(string validName, long? exceptFundId)
    {
        if (funds.Any(fund => fund.Id != exceptFundId && NameComparer.Equals(fund.Name, validName)))
        {
            throw CashbookErrors.FundNameTaken();
        }
    }

    private void EnsurePaymentMethodNameAvailable(string validName, long? exceptPaymentMethodId)
    {
        if (paymentMethods.Any(method => method.Id != exceptPaymentMethodId && NameComparer.Equals(method.Name, validName)))
        {
            throw CashbookErrors.PaymentMethodNameTaken();
        }
    }
}
