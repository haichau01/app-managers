using AppManagers.Shared.Common;
using CarWash.Application.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>
/// Số dư quỹ theo kỳ (F25, M12, M13). Số dư không lưu, tính lại từ giao dịch mỗi lần xem (mục 9.3, quy). Tài khoản đã xoá vẫn hiện ở kỳ
/// còn tiền qua lại, để các quỹ cộng lại đúng bằng tổng.
/// </summary>
public sealed class CashbookBalanceService(ICashbookQueries cashbookQueries, TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public async Task<CashbookBalances> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var period = ReportPeriod.Create(from, to, VietnamClock.DateOf(timeProvider.GetUtcNow()));
        var funds = await cashbookQueries.ListFundsAsync(CurrentBusinessLine, cancellationToken);
        var movements = await cashbookQueries.ListFundMovementsAsync(CurrentBusinessLine, period.Start, period.End, cancellationToken);

        var openings = funds.Select(fund => new FundOpening(fund.Id, FundKinds.ToDomain(fund.Kind), fund.OpeningBalance, fund.StartDate)).ToList();
        var balances = new FundBalances(openings, movements, period.From, period.To);
        return new CashbookBalances(
            period.From,
            period.To,
            BalanceSummary.From(balances.Cash),
            BalanceSummary.From(balances.BankAccounts),
            BalanceSummary.From(balances.Total),
            [.. funds
                .Select(fund => new FundBalanceSummary(fund, BalanceSummary.From(balances.OfFund(fund.Id))))
                .Where(row => !row.Fund.IsDeleted || row.Balance is not { Opening: 0, TotalIn: 0, TotalOut: 0, Closing: 0 })]);
    }
}
