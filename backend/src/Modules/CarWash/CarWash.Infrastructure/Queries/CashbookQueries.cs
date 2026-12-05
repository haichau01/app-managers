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
            fund.IsActive))];
    }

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
}
