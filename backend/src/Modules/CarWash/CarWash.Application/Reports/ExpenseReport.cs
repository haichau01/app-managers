namespace CarWash.Application.Reports;

/// <summary>Khoản chi thuộc loại chi của phiếu tay, hay danh mục hàng của phiếu nhập (6.1 quy tắc 22).</summary>
public static class ExpenseSources
{
    public const string ExpenseType = "EXPENSE_TYPE";
    public const string StockPurchase = "STOCK_PURCHASE";
}

/// <summary>
/// Một phiếu chi trong một nhóm. Phiếu nhập có hàng của nhiều danh mục thì mỗi danh mục một dòng, <see cref="Amount"/> là phần tiền
/// của danh mục đó.
/// </summary>
public sealed record ExpenseEntry(
    long FundEntryId,
    string Code,
    DateTimeOffset OccurredAt,
    string Description,
    string FundName,
    string CreatedByName,
    long Amount);

/// <summary>Nhóm của một khoản chi. <see cref="Id"/>, <see cref="Name"/> trống là phiếu tay chưa chọn loại chi.</summary>
public sealed record ExpenseGroupKey(string Source, long? Id, string? Name);

public sealed record GroupedExpense(ExpenseGroupKey Group, ExpenseEntry Entry);

/// <summary>Một dòng của báo cáo khoản chi, kèm các phiếu, cũ nhất trước.</summary>
public sealed record ExpenseReportRow(string Source, long? GroupId, string Name, long Amount, IReadOnlyList<ExpenseEntry> Entries);

/// <summary>Báo cáo khoản chi M27 (F53): nhóm chi nhiều nhất trước.</summary>
public sealed record ExpenseReport(DateOnly From, DateOnly To, long TotalAmount, IReadOnlyList<ExpenseReportRow> Rows);
