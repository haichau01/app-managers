using CarWash.Domain.Cashbook;

namespace AppManagers.UnitTests.CarWash.Cashbook;

public sealed class FundBalancesTests
{
    private const long CashId = 1;
    private const long AccountAId = 2;
    private const long AccountBId = 3;

    private static readonly DateOnly StartDate = new(2026, 11, 30);
    private static readonly DateOnly Day = new(2026, 12, 1);

    // Ví dụ 6.3: tiền mặt 2.000.000đ, tài khoản 5.000.000đ
    private static readonly FundOpening[] Funds =
    [
        new(CashId, FundKind.Cash, 2_000_000, StartDate),
        new(AccountAId, FundKind.BankAccount, 5_000_000, StartDate),
        new(AccountBId, FundKind.BankAccount, 0, StartDate),
    ];

    private static FundMovement InPeriod(long fundId, FundDirection direction, long amount, long? counterpartFundId = null) =>
        new(fundId, direction, counterpartFundId, IsBeforePeriod: false, amount);

    [Fact]
    public void Example2CashbookOfOneDayMatchesSection63()
    {
        FundMovement[] movements =
        [
            // Đơn mẫu: 500.000đ tiền mặt, 1.000.000đ chuyển khoản
            InPeriod(CashId, FundDirection.In, 500_000),
            InPeriod(AccountAId, FundDirection.In, 1_000_000),
            // Chi tiền điện
            InPeriod(CashId, FundDirection.Out, 300_000),
            // Nộp 400.000đ tiền mặt vào tài khoản
            InPeriod(CashId, FundDirection.Out, 400_000, counterpartFundId: AccountAId),
            InPeriod(AccountAId, FundDirection.In, 400_000, counterpartFundId: CashId),
        ];

        var balances = new FundBalances(Funds, movements, Day, Day);

        Assert.Equal(new FundBalance(2_000_000, 500_000, 700_000, HasStartDateInPeriod: false), balances.Cash);
        Assert.Equal(1_800_000, balances.Cash.Closing);
        Assert.Equal(new FundBalance(5_000_000, 1_400_000, 0, HasStartDateInPeriod: false), balances.BankAccounts);
        Assert.Equal(6_400_000, balances.BankAccounts.Closing);
        Assert.Equal(new FundBalance(7_000_000, 1_500_000, 300_000, HasStartDateInPeriod: false), balances.Total);
        Assert.Equal(8_200_000, balances.Total.Closing);
    }

    [Fact]
    public void TransferBetweenTwoAccountsCountsOnlyInEachAccount()
    {
        FundMovement[] movements =
        [
            InPeriod(AccountAId, FundDirection.Out, 300_000, counterpartFundId: AccountBId),
            InPeriod(AccountBId, FundDirection.In, 300_000, counterpartFundId: AccountAId),
        ];

        var balances = new FundBalances(Funds, movements, Day, Day);

        // 6.1 quy tắc 17: A tính chi, B tính thu; tab Ngân hàng và Tổng quỹ không tính
        Assert.Equal(300_000, balances.OfFund(AccountAId).TotalOut);
        Assert.Equal(300_000, balances.OfFund(AccountBId).TotalIn);
        Assert.Equal(new FundBalance(5_000_000, 0, 0, HasStartDateInPeriod: false), balances.BankAccounts);
        Assert.Equal(new FundBalance(7_000_000, 0, 0, HasStartDateInPeriod: false), balances.Total);
    }

    [Fact]
    public void MovementsBeforeThePeriodGoIntoOpening()
    {
        FundMovement[] movements =
        [
            new(CashId, FundDirection.In, null, IsBeforePeriod: true, 500_000),
            new(CashId, FundDirection.Out, null, IsBeforePeriod: true, 200_000),
            InPeriod(CashId, FundDirection.In, 100_000),
        ];

        var cash = new FundBalances(Funds, movements, Day, Day).Cash;

        Assert.Equal(new FundBalance(2_300_000, 100_000, 0, HasStartDateInPeriod: false), cash);
    }

    [Fact]
    public void FundIsZeroWhenThePeriodEndsBeforeItsStartDate()
    {
        FundOpening[] funds = [new(CashId, FundKind.Cash, 2_000_000, new DateOnly(2026, 12, 5))];

        var cash = new FundBalances(funds, [], Day, Day).Cash;

        Assert.Equal(new FundBalance(0, 0, 0, HasStartDateInPeriod: false), cash);
    }

    [Fact]
    public void PeriodContainingTheStartDateKeepsOpeningBalanceInOpeningAndIsFlagged()
    {
        FundOpening[] funds = [new(CashId, FundKind.Cash, 2_000_000, new DateOnly(2026, 12, 3))];

        var cash = new FundBalances(funds, [], Day, new DateOnly(2026, 12, 7)).Cash;

        // 6.1 quy tắc 16: số dư ban đầu nằm trong đầu kỳ, không nằm trong tổng thu
        Assert.Equal(new FundBalance(2_000_000, 0, 0, HasStartDateInPeriod: true), cash);
    }
}
