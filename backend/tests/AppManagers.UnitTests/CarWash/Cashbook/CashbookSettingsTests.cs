using System.Reflection;
using AppManagers.Shared.Common;
using CarWash.Domain.Cashbook;

namespace AppManagers.UnitTests.CarWash.Cashbook;

public sealed class CashbookSettingsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 6);

    private const long CashFundId = 1;
    private const long AccountAId = 2;
    private const long AccountBId = 3;
    private const long CashMethodId = 10;
    private const long TransferMethodId = 11;

    // Mục 9.5 cộng hai tài khoản: Tiền mặt, Tài khoản A (mặc định), Tài khoản B; hình thức Tiền mặt, Chuyển khoản
    private static CashbookSettings Sample(out List<Fund> funds, out List<PaymentMethod> methods)
    {
        funds = [WithId(Fund.CreateCash("Tiền mặt", Today, Now), CashFundId)];
        methods = [];
        var empty = new CashbookSettings(funds, methods);
        var accountA = WithId(empty.AddBankAccount(BankAccountDetails.Create("Tài khoản A", "VCB", "0123456789"), Today, Now), AccountAId);
        funds.Add(accountA);
        funds.Add(WithId(empty.AddBankAccount(BankAccountDetails.Create("Tài khoản B", null, null), Today, Now), AccountBId));
        empty.ReleaseDefaultFor(accountA, Now);
        empty.MakeDefaultAccount(accountA, Now);
        methods.Add(WithId(PaymentMethod.Create("Tiền mặt", PaymentMethodKind.Cash, CashFundId, 1, Now), CashMethodId));
        methods.Add(WithId(PaymentMethod.Create("Chuyển khoản", PaymentMethodKind.BankTransfer, null, 2, Now), TransferMethodId));
        return new CashbookSettings(funds, methods);
    }

    private static CashbookSettings Sample() => Sample(out _, out _);

    [Fact]
    public void FundNameMustBeUniqueIgnoringCase()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            Sample().AddBankAccount(BankAccountDetails.Create("tài khoản a", null, null), Today, Now));

        Assert.Equal(CashbookErrors.FundNameTakenCode, error.Code);
    }

    [Fact]
    public void BankAccountStartsTodayWithZeroOpeningBalance()
    {
        var account = Sample().AddBankAccount(BankAccountDetails.Create(" Tài khoản C ", " ", "  "), Today, Now);

        Assert.Equal("Tài khoản C", account.Name);
        Assert.Null(account.BankName);
        Assert.Null(account.AccountNumber);
        Assert.Equal(Today, account.StartDate);
        Assert.Equal(0, account.OpeningBalance);
        Assert.False(account.IsDefault);
    }

    [Fact]
    public void BankDetailsLongerThanColumnsAreRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() => BankAccountDetails.Create("A", null, new string('1', Fund.MaxAccountNumberLength + 1)));

        Assert.Equal(CashbookErrors.InvalidBankDetailsCode, error.Code);
    }

    // 9.3: tối đa một tài khoản mặc định
    [Fact]
    public void SettingADefaultAccountReleasesThePreviousOne()
    {
        var settings = Sample(out var funds, out _);
        var accountB = settings.GetBankAccount(AccountBId);

        var mustSet = settings.ReleaseDefaultFor(accountB, Now);
        settings.MakeDefaultAccount(accountB, Now);

        Assert.True(mustSet);
        Assert.Equal([AccountBId], funds.Where(fund => fund.IsDefault).Select(fund => fund.Id));
    }

    [Fact]
    public void DefaultAccountCannotBeSetWithoutReleasingTheOldOne()
    {
        var settings = Sample();

        Assert.Throws<InvalidOperationException>(() => settings.MakeDefaultAccount(settings.GetBankAccount(AccountBId), Now));
    }

    // M13: không ngừng dùng tài khoản mặc định khi chưa chọn tài khoản khác
    [Fact]
    public void DefaultAccountCannotBeDeactivated()
    {
        var error = Assert.Throws<BusinessRuleException>(() => Sample().DeactivateAccount(AccountAId, Now));

        Assert.Equal(CashbookErrors.DefaultFundCannotBeDeactivatedCode, error.Code);
    }

    [Fact]
    public void AccountChosenByAnActivePaymentMethodCannotBeDeactivated()
    {
        var settings = Sample(out _, out var methods);
        methods.Add(WithId(settings.AddPaymentMethod("Quẹt thẻ", PaymentMethodKind.BankTransfer, AccountBId, Now), 20));

        var error = Assert.Throws<BusinessRuleException>(() => settings.DeactivateAccount(AccountBId, Now));

        Assert.Equal(CashbookErrors.FundUsedByPaymentMethodCode, error.Code);
        Assert.Equal("Quẹt thẻ", error.Details[CashbookErrors.PaymentMethodNameDetail]);
    }

    // TC F17: "Quẹt thẻ" gắn một tài khoản
    [Fact]
    public void BankTransferMethodKeepsTheChosenAccount()
    {
        var method = Sample().AddPaymentMethod("Quẹt thẻ", PaymentMethodKind.BankTransfer, AccountBId, Now);

        Assert.Equal(AccountBId, method.DefaultFundId);
        Assert.Equal(3, method.SortOrder);
        Assert.True(method.IsActive);
    }

    // 9.3: tiền mặt luôn vào quỹ tiền mặt
    [Fact]
    public void CashMethodAlwaysUsesTheCashFund()
    {
        var method = Sample().AddPaymentMethod("Tiền mặt 2", PaymentMethodKind.Cash, AccountBId, Now);

        Assert.Equal(CashFundId, method.DefaultFundId);
    }

    [Fact]
    public void BankTransferMethodCannotUseAnInactiveAccount()
    {
        var settings = Sample();
        settings.DeactivateAccount(AccountBId, Now);

        var error = Assert.Throws<BusinessRuleException>(() =>
            settings.AddPaymentMethod("Quẹt thẻ", PaymentMethodKind.BankTransfer, AccountBId, Now));

        Assert.Equal(CashbookErrors.InvalidDefaultFundCode, error.Code);
    }

    [Fact]
    public void PaymentMethodNameMustBeUniqueIgnoringCase()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            Sample().AddPaymentMethod("chuyển khoản", PaymentMethodKind.BankTransfer, null, Now));

        Assert.Equal(CashbookErrors.PaymentMethodNameTakenCode, error.Code);
    }

    // M20: không đổi loại sau khi đã dùng
    [Fact]
    public void KindOfAUsedPaymentMethodCannotChange()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            Sample().UpdatePaymentMethod(TransferMethodId, "Chuyển khoản", PaymentMethodKind.Cash, null, hasPayments: true, Now));

        Assert.Equal(CashbookErrors.PaymentMethodKindLockedCode, error.Code);
    }

    [Fact]
    public void KindOfAnUnusedPaymentMethodCanChange()
    {
        var settings = Sample();

        settings.UpdatePaymentMethod(TransferMethodId, "Tiền mặt quầy 2", PaymentMethodKind.Cash, null, hasPayments: false, Now);

        var method = settings.GetPaymentMethod(TransferMethodId);
        Assert.Equal(PaymentMethodKind.Cash, method.Kind);
        Assert.Equal(CashFundId, method.DefaultFundId);
    }

    // M20: không ngừng dùng được hình thức cuối cùng
    [Fact]
    public void LastActivePaymentMethodCannotBeDeactivated()
    {
        var settings = Sample();
        settings.DeactivatePaymentMethod(TransferMethodId, Now);

        var error = Assert.Throws<BusinessRuleException>(() => settings.DeactivatePaymentMethod(CashMethodId, Now));

        Assert.Equal(CashbookErrors.LastPaymentMethodCode, error.Code);
    }

    [Fact]
    public void DeactivatingTwiceChangesNothing()
    {
        var settings = Sample();
        settings.DeactivatePaymentMethod(TransferMethodId, Now);

        Assert.False(settings.DeactivatePaymentMethod(TransferMethodId, Now));
    }

    // M13: không có giao dịch nào nằm trước ngày bắt đầu của quỹ (6.1 quy tắc 16)
    [Fact]
    public void StartDateAfterTheFirstEntryIsRejected()
    {
        var firstEntryDate = Today.AddDays(-3);

        var error = Assert.Throws<BusinessRuleException>(() =>
            Sample().SetOpening(CashFundId, 2_000_000, firstEntryDate.AddDays(1), Today, firstEntryDate, Now));

        Assert.Equal(CashbookErrors.InvalidFundStartDateCode, error.Code);
    }

    [Fact]
    public void OpeningCanStartOnTheDayOfTheFirstEntry()
    {
        var settings = Sample();
        var firstEntryDate = Today.AddDays(-3);

        settings.SetOpening(CashFundId, -500_000, firstEntryDate, Today, firstEntryDate, Now);

        Assert.Equal(-500_000, settings.CashFund.OpeningBalance);
        Assert.Equal(firstEntryDate, settings.CashFund.StartDate);
    }

    private static TEntity WithId<TEntity>(TEntity entity, long id)
    {
        typeof(TEntity).GetProperty("Id", BindingFlags.Instance | BindingFlags.Public)!.SetValue(entity, id);
        return entity;
    }
}
