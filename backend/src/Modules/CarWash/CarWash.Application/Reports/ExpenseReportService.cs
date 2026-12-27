using AppManagers.Shared.Common;
using CarWash.Application.Common;
using CarWash.Domain.Common;

namespace CarWash.Application.Reports;

/// <summary>Báo cáo khoản chi M27 (F53; chỉ chủ tiệm, Api kiểm tra vai trò). Màn hình và file xuất cùng lấy ở đây nên luôn khớp.</summary>
public sealed class ExpenseReportService(IReportQueries reportQueries, TimeProvider timeProvider)
{
    private const string UnclassifiedName = "Chưa phân loại";

    // shortcut: trả mọi phiếu của kỳ trong một lần, chuyển sang tải theo trang nếu một kỳ có hàng nghìn phiếu chi
    public async Task<ExpenseReport> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var period = ReportPeriod.Create(from, to, VietnamClock.DateOf(timeProvider.GetUtcNow()));
        var expenses = await reportQueries.ListExpensesAsync(BusinessLine.CarWash, period.Start, period.End, cancellationToken);
        var rows = expenses
            .GroupBy(expense => expense.Group, expense => expense.Entry)
            .Select(group => new ExpenseReportRow(
                group.Key.Source,
                group.Key.Id,
                NameOf(group.Key),
                group.Sum(entry => entry.Amount),
                [.. group.OrderBy(entry => entry.OccurredAt).ThenBy(entry => entry.FundEntryId)]))
            .OrderByDescending(row => row.Amount)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();
        return new ExpenseReport(period.From, period.To, rows.Sum(row => row.Amount), rows);
    }

    private static string NameOf(ExpenseGroupKey group) =>
        group.Source == ExpenseSources.StockPurchase ? $"Nhập hàng: {group.Name}" : group.Name ?? UnclassifiedName;
}
