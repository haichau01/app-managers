using System.Globalization;
using AppManagers.Shared.Common;
using CarWash.Application.Cashbook;
using CarWash.Application.Common;
using CarWash.Domain.Common;

namespace CarWash.Application.Reports.Exports;

/// <summary>
/// Báo cáo quỹ (F29, mục 10.2): phần Tiền mặt, Tài khoản, Tổng hợp. Số dư lấy từ cùng chỗ với M12, M13 nên file khớp màn hình
/// (NT07). Phiếu đã huỷ không có trong file; giao dịch cũ nhất trước.
/// </summary>
public sealed class FundReportExporter(
    CashbookBalanceService balanceService,
    ICashbookQueries cashbookQueries,
    ExportStamps stamps,
    TimeProvider timeProvider)
{
    private const string TransferNote = " (không tính vào tổng)";

    private static readonly ExportColumn[] EntryColumns =
    [
        new("Thời gian", ExportColumnTypes.DateTime),
        new("Mã phiếu", ExportColumnTypes.Text),
        new("Nội dung", ExportColumnTypes.Text),
        new("Mã hoá đơn", ExportColumnTypes.Text),
        new("Quỹ", ExportColumnTypes.Text),
        new("Thu", ExportColumnTypes.Money),
        new("Chi", ExportColumnTypes.Money),
        new("Người tạo", ExportColumnTypes.Text),
    ];

    private static readonly ExportColumn[] BalanceColumns =
    [
        new("Quỹ", ExportColumnTypes.Text),
        new("Đầu kỳ", ExportColumnTypes.Money),
        new("Tổng thu", ExportColumnTypes.Money),
        new("Tổng chi", ExportColumnTypes.Money),
        new("Cuối kỳ", ExportColumnTypes.Money),
    ];

    /// <param name="parts">Các phần đã chọn ở M19, là <see cref="FundScopes"/>; ít nhất một phần.</param>
    public async Task<ExportDocument> CreateAsync(
        DateOnly from,
        DateOnly to,
        IReadOnlyCollection<string> parts,
        string createdByName,
        CancellationToken cancellationToken)
    {
        var stamp = await stamps.CreateAsync(createdByName, cancellationToken);
        var balances = await balanceService.GetAsync(from, to, cancellationToken);
        var period = ReportPeriod.Create(from, to, VietnamClock.DateOf(timeProvider.GetUtcNow()));
        var entries = await cashbookQueries.ListActiveFundEntriesAsync(BusinessLine.CarWash, period.Start, period.End, cancellationToken);

        var sections = new List<ExportSection>();
        if (parts.Contains(FundScopes.Cash))
        {
            sections.Add(CashSection(balances, entries));
        }

        if (parts.Contains(FundScopes.BankAccounts))
        {
            sections.Add(BankAccountsSection(balances, entries));
        }

        if (parts.Contains(FundScopes.Total))
        {
            sections.Add(SummarySection(balances, entries));
        }

        return new ExportDocument(
            $"BaoCaoQuy_{ExportStamp.FileDate(balances.From)}_{ExportStamp.FileDate(balances.To)}",
            stamp.ShopName,
            "Báo cáo quỹ",
            [ExportStamp.PeriodLine(balances.From, balances.To), stamp.CreatedLine],
            IsLandscape: true,
            sections);
    }

    private static ExportSection CashSection(CashbookBalances balances, IReadOnlyList<FundEntryListItem> entries)
    {
        var cashFundIds = FundIdsOf(balances, FundKinds.Cash);
        var balanceTable = new ExportTable(
            [new("", ExportColumnTypes.Text), new("", ExportColumnTypes.Money)],
            TotalRow: null,
            [
                ["Đầu kỳ", balances.Cash.Opening],
                ["Tổng thu", balances.Cash.TotalIn],
                ["Tổng chi", balances.Cash.TotalOut],
                ["Cuối kỳ", balances.Cash.Closing],
            ],
            Notes: []);
        return new ExportSection("Tiền mặt", [balanceTable, EntryTable(entries.Where(entry => cashFundIds.Contains(entry.FundId)), entry => entry.Description)]);
    }

    private static ExportSection BankAccountsSection(CashbookBalances balances, IReadOnlyList<FundEntryListItem> entries)
    {
        var accountIds = FundIdsOf(balances, FundKinds.BankAccount);
        var balanceTable = new ExportTable(
            BalanceColumns,
            BalanceRow("Tài khoản", balances.BankAccounts),
            [.. balances.Funds.Where(fund => accountIds.Contains(fund.Fund.Id)).Select(fund => BalanceRow(fund.Fund.Name, fund.Balance))],
            Notes: []);
        return new ExportSection("Tài khoản", [balanceTable, EntryTable(entries.Where(entry => accountIds.Contains(entry.FundId)), entry => entry.Description)]);
    }

    private static ExportSection SummarySection(CashbookBalances balances, IReadOnlyList<FundEntryListItem> entries)
    {
        // Chuyển quỹ có hai dòng cùng số tiền, một thu một chi; tính một lần theo dòng chi
        var transferredAmount = entries
            .Where(entry => entry.Kind == FundEntryKinds.FundTransfer && entry.Direction == FundDirections.Out)
            .Sum(entry => entry.Amount);
        IReadOnlyList<string> notes = transferredAmount > 0
            ? [string.Create(CultureInfo.InvariantCulture, $"Chuyển quỹ {MoneyText(transferredAmount)}đ không tính vào thu/chi của Tổng quỹ")]
            : [];
        var balanceTable = new ExportTable(
            BalanceColumns,
            TotalRow: null,
            [
                BalanceRow("Tổng quỹ", balances.Total),
                BalanceRow("Tiền mặt", balances.Cash),
                BalanceRow("Tài khoản", balances.BankAccounts),
            ],
            notes);
        return new ExportSection("Tổng hợp", [balanceTable, EntryTable(entries, SummaryDescription)]);
    }

    private static string SummaryDescription(FundEntryListItem entry) =>
        entry.Kind == FundEntryKinds.FundTransfer ? entry.Description + TransferNote : entry.Description;

    private static ExportTable EntryTable(IEnumerable<FundEntryListItem> entries, Func<FundEntryListItem, string> describe) =>
        new(
            EntryColumns,
            TotalRow: null,
            [
                .. entries.Select(entry => (IReadOnlyList<object?>)
                [
                    entry.OccurredAt,
                    entry.Code,
                    describe(entry),
                    entry.InvoiceCode,
                    entry.FundName,
                    entry.Direction == FundDirections.In ? entry.Amount : null,
                    entry.Direction == FundDirections.Out ? entry.Amount : null,
                    entry.CreatedByName,
                ]),
            ],
            Notes: []);

    private static object?[] BalanceRow(string name, BalanceSummary balance) =>
        [name, balance.Opening, balance.TotalIn, balance.TotalOut, balance.Closing];

    private static HashSet<long> FundIdsOf(CashbookBalances balances, string kind) =>
        [.. balances.Funds.Where(fund => fund.Fund.Kind == kind).Select(fund => fund.Fund.Id)];

    // Ghi chú là chữ nên tự định dạng như 1.500.000 (mục 10.1)
    private static string MoneyText(long amount) => amount.ToString("#,##0", CultureInfo.InvariantCulture).Replace(',', '.');
}
