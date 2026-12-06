using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class CashbookQueries(AppDbContext dbContext) : ICashbookQueries
{
    public async Task<IReadOnlyList<FundSummary>> ListFundsAsync(BusinessLine businessLine, CancellationToken cancellationToken)
    {
        var funds = await dbContext.Set<Fund>()
            .AsNoTracking()
            .Where(fund => fund.BusinessLine == businessLine)
            .OrderBy(fund => fund.Kind == FundKind.Cash ? 0 : 1)
            .ThenBy(fund => fund.Id)
            .ToListAsync(cancellationToken);
        return [.. funds.Select(fund => new FundSummary(
            fund.Id,
            fund.Name,
            FundKinds.From(fund.Kind),
            fund.BankName,
            fund.AccountNumber,
            fund.IsDefault,
            fund.IsActive,
            fund.OpeningBalance,
            fund.StartDate))];
    }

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

    public Task<DateTimeOffset?> FirstEntryTimeAsync(long fundId, CancellationToken cancellationToken) =>
        dbContext.Set<FundEntry>()
            .Where(entry => entry.FundId == fundId)
            .MinAsync(entry => (DateTimeOffset?)entry.OccurredAt, cancellationToken);

    public async Task<IReadOnlyList<PaymentMethodSummary>> ListPaymentMethodsAsync(CancellationToken cancellationToken)
    {
        var methods = await dbContext.Set<PaymentMethod>()
            .AsNoTracking()
            .OrderBy(method => method.SortOrder)
            .ThenBy(method => method.Id)
            .Select(method => new
            {
                Method = method,
                HasPayments = dbContext.Set<Payment>().Any(payment => payment.PaymentMethodId == method.Id),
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

    public Task<bool> PaymentMethodHasPaymentsAsync(long paymentMethodId, CancellationToken cancellationToken) =>
        dbContext.Set<Payment>().AnyAsync(payment => payment.PaymentMethodId == paymentMethodId, cancellationToken);

    private sealed class FundMovementRow
    {
        public long FundId { get; init; }

        public bool IsIn { get; init; }

        public long? CounterpartFundId { get; init; }

        public bool IsBeforePeriod { get; init; }

        public long Amount { get; init; }
    }
}
