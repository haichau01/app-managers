using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using CarWash.Application.Cashbook;
using CarWash.Application.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class CashbookQueries(AppDbContext dbContext) : ICashbookQueries
{
    // Như M08: mỗi lần 50 dòng, nút Xem thêm

    public async Task<IReadOnlyList<FundSummary>> ListFundsAsync(BusinessLine businessLine, CancellationToken cancellationToken)
    {
        var funds = await dbContext.Set<Fund>()
            .AsNoTracking()
            .Where(fund => fund.BusinessLine == businessLine)
            .OrderBy(fund => fund.Kind == FundKind.Cash ? 0 : 1)
            .ThenBy(fund => fund.Id)
            .Select(fund => new { Fund = fund, IsDeleted = EF.Property<long?>(fund, TrashModel.TrashEntryId) != null })
            .ToListAsync(cancellationToken);
        return [.. funds.Select(row => (row.Fund, row.IsDeleted)).Select(row => ToSummary(row.Fund, row.IsDeleted))];
    }

    private static FundSummary ToSummary(Fund fund, bool isDeleted) =>
        new(
            fund.Id,
            fund.Name,
            FundKinds.From(fund.Kind),
            fund.BankName,
            fund.AccountNumber,
            fund.IsDefault,
            fund.IsActive,
            fund.OpeningBalance,
            fund.StartDate,
            isDeleted);

    public async Task<IReadOnlyList<FundMovement>> ListFundMovementsAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken)
    {
        var businessLineValue = EnumDatabaseValues.From(businessLine);
        var activeValue = EnumDatabaseValues.From(DocumentStatus.Active);
        var transferValue = EnumDatabaseValues.From(FundEntryKind.FundTransfer);
        var inValue = EnumDatabaseValues.From(FundDirection.In);

        // Hai đầu của một lần chuyển quỹ cùng mã phiếu, khác chiều (mục 9.3): nối để biết quỹ bên kia (6.1 quy tắc 17)
        var rows = await dbContext.Database
            .SqlQuery<FundMovementRow>($"""
                SELECT entry.fund_id AS "FundId",
                       entry.direction = {inValue} AS "IsIn",
                       counterpart.fund_id AS "CounterpartFundId",
                       entry.occurred_at < {periodStart} AS "IsBeforePeriod",
                       SUM(entry.amount)::bigint AS "Amount"
                FROM fund_entries AS entry
                JOIN funds AS fund ON fund.id = entry.fund_id
                LEFT JOIN fund_entries AS counterpart
                    ON entry.kind = {transferValue}
                    AND counterpart.kind = {transferValue}
                    AND counterpart.code = entry.code
                    AND counterpart.direction <> entry.direction
                WHERE fund.business_line = {businessLineValue}
                  AND entry.status = {activeValue}
                  AND entry.trash_entry_id IS NULL
                  AND entry.occurred_at < {periodEnd}
                GROUP BY 1, 2, 3, 4
                """)
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => new FundMovement(
            row.FundId,
            row.IsIn ? FundDirection.In : FundDirection.Out,
            row.CounterpartFundId,
            row.IsBeforePeriod,
            row.Amount))];
    }

    // Tính cả phiếu trong Thùng rác: khôi phục thì phiếu không được nằm trước ngày bắt đầu của quỹ (F54)
    public Task<DateTimeOffset?> FirstEntryTimeAsync(long fundId, CancellationToken cancellationToken) =>
        dbContext.Set<FundEntry>()
            .IgnoreQueryFilters()
            .Where(entry => entry.FundId == fundId)
            .MinAsync(entry => (DateTimeOffset?)entry.OccurredAt, cancellationToken);

    public async Task<FundEntryListPage> ListFundEntriesAsync(
        IReadOnlyCollection<long> scopeFundIds,
        IReadOnlyCollection<long> fundIds,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        FundEntryKind? kind,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var ids = fundIds.ToList();
        var entries = dbContext.Set<FundEntry>()
            .AsNoTracking()
            .Where(entry => ids.Contains(entry.FundId) && entry.OccurredAt >= periodStart && entry.OccurredAt < periodEnd);
        if (kind is { } selectedKind)
        {
            entries = entries.Where(entry => entry.Kind == selectedKind);
        }

        var totalCount = await entries.CountAsync(cancellationToken);
        var rows = await WithLinks(entries.OrderByDescending(entry => entry.OccurredAt).ThenByDescending(entry => entry.Id))
            .Skip(page.Skip)
            .Take(page.Size)
            .ToListAsync(cancellationToken);
        var items = await ToListItemsAsync(rows, scopeFundIds, cancellationToken);
        return new FundEntryListPage(items, totalCount, page.Page, page.Size);
    }

    public async Task<IReadOnlyList<FundEntryListItem>> ListActiveFundEntriesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken)
    {
        var fundIds = dbContext.Set<Fund>().Where(fund => fund.BusinessLine == businessLine).Select(fund => fund.Id);
        var rows = await WithLinks(dbContext.Set<FundEntry>()
                .AsNoTracking()
                .Where(entry => fundIds.Contains(entry.FundId)
                    && entry.Status == DocumentStatus.Active
                    && entry.OccurredAt >= periodStart
                    && entry.OccurredAt < periodEnd)
                .OrderBy(entry => entry.OccurredAt)
                .ThenBy(entry => entry.Id))
            .ToListAsync(cancellationToken);
        return await ToListItemsAsync(rows, [.. await fundIds.ToListAsync(cancellationToken)], cancellationToken);
    }

    private async Task<List<FundEntryListItem>> ToListItemsAsync(
        List<FundEntryRow> rows,
        IReadOnlyCollection<long> scopeFundIds,
        CancellationToken cancellationToken)
    {
        var fundNames = await FundNamesAsync(cancellationToken);
        var userNames = await UserNames.LoadAsync(dbContext, rows.Select(row => (long?)row.Entry.CreatedById), cancellationToken);

        return [.. rows.Select(row => new FundEntryListItem(
            row.Entry.Id,
            row.Entry.Code,
            EnumDatabaseValues.From(row.Entry.Kind),
            EnumDatabaseValues.From(row.Entry.Direction),
            row.Entry.FundId,
            fundNames[row.Entry.FundId],
            row.CounterpartFundId is { } counterpartId ? fundNames[counterpartId] : null,
            row.Entry.Amount,
            row.Entry.OccurredAt,
            DescriptionWithType(row),
            row.Entry.OrderId,
            row.InvoiceCode,
            userNames[row.Entry.CreatedById],
            EnumDatabaseValues.From(row.Entry.Status),
            row.CounterpartFundId is { } otherId && scopeFundIds.Contains(otherId)))];
    }

    public async Task<FundEntryDetail?> FindFundEntryAsync(BusinessLine businessLine, long fundEntryId, CancellationToken cancellationToken)
    {
        var row = await WithLinks(dbContext.Set<FundEntry>()
                .AsNoTracking()
                .Where(entry => entry.Id == fundEntryId
                    && dbContext.Set<Fund>().Any(fund => fund.Id == entry.FundId && fund.BusinessLine == businessLine)))
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var entry = row.Entry;
        var fundNames = await FundNamesAsync(cancellationToken);
        var userNames = await UserNames.LoadAsync(dbContext, [entry.CreatedById, entry.CancelledById], cancellationToken);
        return new FundEntryDetail(
            entry.Id,
            entry.Code,
            EnumDatabaseValues.From(entry.Kind),
            EnumDatabaseValues.From(entry.Direction),
            entry.FundId,
            fundNames[entry.FundId],
            row.CounterpartFundId,
            row.CounterpartFundId is { } counterpartId ? fundNames[counterpartId] : null,
            entry.Amount,
            entry.OccurredAt,
            entry.Description,
            entry.OrderId,
            row.InvoiceCode,
            userNames[entry.CreatedById],
            entry.CreatedAt,
            EnumDatabaseValues.From(entry.Status),
            entry.CancelReason,
            entry.CancelledById is { } cancelledById ? userNames[cancelledById] : null,
            entry.CancelledAt,
            entry.IsManual,
            row.ExpenseTypeName);
    }

    public async Task<IReadOnlyList<ExpenseTypeSummary>> ListExpenseTypesAsync(CancellationToken cancellationToken) =>
        await dbContext.Set<ExpenseType>()
            .AsNoTracking()
            .NotInTrash()
            .OrderBy(type => type.Id)
            .Select(type => new ExpenseTypeSummary(type.Id, type.Name, type.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PaymentMethodSummary>> ListPaymentMethodsAsync(CancellationToken cancellationToken)
    {
        var methods = await dbContext.Set<PaymentMethod>()
            .AsNoTracking()
            .NotInTrash()
            .OrderBy(method => method.SortOrder)
            .ThenBy(method => method.Id)
            .Select(method => new
            {
                Method = method,
                HasPayments = dbContext.Set<Payment>().Any(payment => payment.PaymentMethodId == method.Id)
                    || dbContext.Set<DebtReceipt>().Any(receipt => receipt.PaymentMethodId == method.Id),
            })
            .ToListAsync(cancellationToken);
        return [.. methods.Select(row => new PaymentMethodSummary(
            row.Method.Id,
            row.Method.Name,
            PaymentMethodKinds.From(row.Method.Kind),
            row.Method.DefaultFundId,
            row.Method.SortOrder,
            row.Method.IsActive,
            row.HasPayments))];
    }

    // Thu nợ cũng tính là đã dùng: phiếu thu nợ tiền mặt có tiền khách đưa, tiền thối (M20, không đổi loại sau khi dùng)
    public async Task<bool> PaymentMethodHasPaymentsAsync(long paymentMethodId, CancellationToken cancellationToken) =>
        await dbContext.Set<Payment>().AnyAsync(payment => payment.PaymentMethodId == paymentMethodId, cancellationToken)
        || await dbContext.Set<DebtReceipt>().AnyAsync(receipt => receipt.PaymentMethodId == paymentMethodId, cancellationToken);

    // Chuyển quỹ: quỹ bên kia là dòng cùng mã CQ, khác chiều (mục 9.3). Phiếu của đơn: mã hoá đơn để mở M09
    private IQueryable<FundEntryRow> WithLinks(IQueryable<FundEntry> entries) =>
        entries.Select(entry => new FundEntryRow
        {
            Entry = entry,
            CounterpartFundId = entry.Kind == FundEntryKind.FundTransfer
                ? dbContext.Set<FundEntry>()
                    .Where(other => other.Kind == FundEntryKind.FundTransfer && other.Code == entry.Code && other.Direction != entry.Direction)
                    .Select(other => (long?)other.FundId)
                    .FirstOrDefault()
                : null,
            InvoiceCode = dbContext.Set<Order>().Where(order => order.Id == entry.OrderId).Select(order => order.InvoiceCode).FirstOrDefault(),
            ExpenseTypeName = dbContext.Set<ExpenseType>().Where(type => type.Id == entry.ExpenseTypeId).Select(type => type.Name).FirstOrDefault(),
        });

    // Ghi chú như "kỳ tháng 12" đứng một mình thì không biết chi gì; ghi chú để trống đã là tên loại chi (M14)
    private static string DescriptionWithType(FundEntryRow row) =>
        row.ExpenseTypeName is null || row.ExpenseTypeName == row.Entry.Description
            ? row.Entry.Description
            : $"{row.ExpenseTypeName}: {row.Entry.Description}";

    // Quỹ của mảng chỉ vài dòng: nạp hết để ghép tên
    private Task<Dictionary<long, string>> FundNamesAsync(CancellationToken cancellationToken) =>
        dbContext.Set<Fund>().AsNoTracking().ToDictionaryAsync(fund => fund.Id, fund => fund.Name, cancellationToken);

    private sealed class FundEntryRow
    {
        public FundEntry Entry { get; init; } = null!;

        public long? CounterpartFundId { get; init; }

        public string? InvoiceCode { get; init; }

        public string? ExpenseTypeName { get; init; }
    }

    private sealed class FundMovementRow
    {
        public long FundId { get; init; }

        public bool IsIn { get; init; }

        public long? CounterpartFundId { get; init; }

        public bool IsBeforePeriod { get; init; }

        public long Amount { get; init; }
    }
}
