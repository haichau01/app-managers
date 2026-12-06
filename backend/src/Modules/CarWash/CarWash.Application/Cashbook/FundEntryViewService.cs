using AppManagers.Shared.Common;
using CarWash.Application.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>Giao dịch của sổ quỹ M12 và chi tiết phiếu (F25, F27; chỉ chủ tiệm, Api kiểm tra vai trò).</summary>
public sealed class FundEntryViewService(ICashbookQueries cashbookQueries, TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public async Task<FundEntryListPage> ListAsync(FundEntryListFilter filter, CancellationToken cancellationToken)
    {
        var period = ReportPeriod.Create(filter.From, filter.To, VietnamClock.DateOf(timeProvider.GetUtcNow()));
        var funds = await cashbookQueries.ListFundsAsync(CurrentBusinessLine, cancellationToken);
        var scopeFundIds = funds.Where(fund => IsInScope(fund, filter.Scope)).Select(fund => fund.Id).ToList();

        // Lọc một quỹ ngoài tab đang xem thì không có giao dịch nào
        var fundIds = filter.FundId is { } fundId ? scopeFundIds.Where(id => id == fundId).ToList() : scopeFundIds;
        return await cashbookQueries.ListFundEntriesAsync(
            scopeFundIds,
            fundIds,
            period.Start,
            period.End,
            filter.Kind is { } kind ? FundEntryKinds.ToDomain(kind) : null,
            filter.Page,
            cancellationToken);
    }

    public async Task<FundEntryDetail> GetAsync(long fundEntryId, CancellationToken cancellationToken) =>
        await cashbookQueries.FindFundEntryAsync(CurrentBusinessLine, fundEntryId, cancellationToken) ?? throw CashbookErrors.FundEntryNotFound();

    private static bool IsInScope(FundSummary fund, string scope) => scope switch
    {
        FundScopes.Cash => fund.Kind == FundKinds.Cash,
        FundScopes.BankAccounts => fund.Kind == FundKinds.BankAccount,
        _ => true,
    };
}
