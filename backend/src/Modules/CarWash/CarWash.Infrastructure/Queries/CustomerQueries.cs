using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Common;
using CarWash.Application.Common;
using CarWash.Application.Receivables;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using CarWash.Infrastructure.Repositories.Receivables;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class CustomerQueries(AppDbContext dbContext) : ICustomerQueries
{
    // Q2 rà giai đoạn 2: như M08, mỗi lần 50 khách, nút Xem thêm

    public async Task<CustomerListPage> ListAsync(
        BusinessLine businessLine,
        string? search,
        string filter,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var customers = Searched(dbContext.Set<Customer>().AsNoTracking().Where(customer => customer.BusinessLine == businessLine), search);
        if (filter == CustomerFilters.Owing)
        {
            var owingIds = InvoiceDebts.All(dbContext, businessLine).Select(debt => debt.CustomerId);
            customers = customers.Where(customer => owingIds.Contains(customer.Id));
        }

        var totalCount = await customers.CountAsync(cancellationToken);
        var rows = await customers
            .OrderBy(customer => customer.UnaccentedName)
            .ThenBy(customer => customer.Id)
            .Skip(page.Skip)
            .Take(page.Size)
            .ToListAsync(cancellationToken);
        var debts = await DebtsByCustomerAsync(businessLine, [.. rows.Select(customer => customer.Id)], cancellationToken);
        return new CustomerListPage([.. rows.Select(customer => Summary(customer, debts))], totalCount, page.Page, page.Size, TotalDebt: null);
    }

    public async Task<IReadOnlyList<Debtor>> ListDebtorsAsync(BusinessLine businessLine, CancellationToken cancellationToken)
    {
        var debts = await InvoiceDebts.All(dbContext, businessLine)
            .GroupBy(debt => debt.CustomerId)
            .Select(group => new
            {
                CustomerId = group.Key,
                OwedInvoiceCount = group.Count(),
                RemainingDebt = group.Sum(debt => debt.Remaining),
                OldestDebtAt = group.Min(debt => debt.CompletedAt),
            })
            .Join(
                dbContext.Set<Customer>().AsNoTracking(),
                debt => debt.CustomerId,
                customer => customer.Id,
                (debt, customer) => new { Customer = customer, debt.OwedInvoiceCount, debt.RemainingDebt, debt.OldestDebtAt })
            .OrderBy(row => row.Customer.UnaccentedName)
            .ThenBy(row => row.Customer.Id)
            .ToListAsync(cancellationToken);
        return [.. debts.Select(row => new Debtor(
            row.Customer.Name,
            row.Customer.Phone,
            row.Customer.LicensePlate,
            row.OwedInvoiceCount,
            row.RemainingDebt,
            row.OldestDebtAt))];
    }

    public async Task<long> TotalDebtAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        await InvoiceDebts.All(dbContext, businessLine).SumAsync(debt => (long?)debt.Remaining, cancellationToken) ?? 0;

    public async Task<CustomerDetail?> FindAsync(long customerId, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Set<Customer>().AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == customerId, cancellationToken);
        if (customer is null)
        {
            return null;
        }

        var owed = await InvoiceDebts.Of(dbContext, customerId)
            .Join(
                dbContext.Set<Order>(),
                debt => debt.OrderId,
                order => order.Id,
                (debt, order) => new { debt.OrderId, InvoiceCode = order.InvoiceCode!, debt.CompletedAt, order.AmountDue, order.DebtAmount, debt.Remaining })
            .OrderBy(row => row.CompletedAt)
            .ThenBy(row => row.OrderId)
            .ToListAsync(cancellationToken);
        var receipts = await dbContext.Set<DebtReceipt>()
            .AsNoTracking()
            .Where(receipt => receipt.CustomerId == customerId)
            .OrderByDescending(receipt => receipt.OccurredAt)
            .ThenByDescending(receipt => receipt.Id)
            .Join(
                dbContext.Set<PaymentMethod>(),
                receipt => receipt.PaymentMethodId,
                method => method.Id,
                (receipt, method) => new { Receipt = receipt, PaymentMethodName = method.Name })
            .ToListAsync(cancellationToken);
        var userNames = await UserNames.LoadAsync(dbContext, receipts.Select(row => (long?)row.Receipt.CreatedById), cancellationToken);

        return new CustomerDetail(
            customer.Id,
            customer.Name,
            customer.Phone,
            customer.LicensePlate,
            customer.CanOweDebt,
            customer.IsActive,
            owed.Sum(row => row.Remaining),
            owed.Count > 0 ? owed[0].CompletedAt : null,
            [.. owed.Select(row => new OwedInvoice(row.OrderId, row.InvoiceCode, row.CompletedAt, row.AmountDue, row.DebtAmount, row.Remaining))],
            [.. receipts.Select(row => new DebtReceiptSummary(
                row.Receipt.Id,
                row.Receipt.Code,
                row.Receipt.OccurredAt,
                row.Receipt.Amount,
                row.PaymentMethodName,
                EnumDatabaseValues.From(row.Receipt.Status),
                row.Receipt.CancelReason,
                userNames[row.Receipt.CreatedById]))]);
    }

    public async Task<IReadOnlyList<PhoneMatch>> ListPhoneMatchesAsync(
        BusinessLine businessLine,
        string phone,
        long? exceptCustomerId,
        CancellationToken cancellationToken) =>
        await dbContext.Set<Customer>()
            .AsNoTracking()
            .Where(customer => customer.BusinessLine == businessLine && customer.Phone == phone && customer.Id != exceptCustomerId)
            .OrderBy(customer => customer.Id)
            .Select(customer => new PhoneMatch(customer.Id, customer.Name))
            .ToListAsync(cancellationToken);

    // Tên tìm không dấu như M03 (F10); số điện thoại lưu chỉ chữ số; biển số lưu chữ hoa
    private static IQueryable<Customer> Searched(IQueryable<Customer> customers, string? search)
    {
        var text = NameRules.Normalize(search);
        if (text.Length == 0)
        {
            return customers;
        }

        var unaccented = DiacriticsRemover.ToUnaccentedLowercase(text);
        var upper = text.ToUpperInvariant();
        return customers.Where(customer =>
            customer.UnaccentedName.Contains(unaccented)
            || (customer.Phone != null && customer.Phone.Contains(text))
            || (customer.LicensePlate != null && customer.LicensePlate.Contains(upper)));
    }

    private static CustomerSummary Summary(Customer customer, Dictionary<long, (long Remaining, DateTimeOffset OldestAt)> debts)
    {
        var hasDebt = debts.TryGetValue(customer.Id, out var debt);
        return new CustomerSummary(
            customer.Id,
            customer.Name,
            customer.Phone,
            customer.LicensePlate,
            customer.CanOweDebt,
            customer.IsActive,
            hasDebt ? debt.Remaining : 0,
            hasDebt ? debt.OldestAt : null);
    }

    private async Task<Dictionary<long, (long Remaining, DateTimeOffset OldestAt)>> DebtsByCustomerAsync(
        BusinessLine businessLine,
        IReadOnlyCollection<long> customerIds,
        CancellationToken cancellationToken)
    {
        var ids = customerIds.ToList();
        var rows = await InvoiceDebts.All(dbContext, businessLine)
            .Where(debt => ids.Contains(debt.CustomerId))
            .Select(debt => new { debt.CustomerId, debt.Remaining, debt.CompletedAt })
            .ToListAsync(cancellationToken);
        return rows
            .GroupBy(row => row.CustomerId)
            .ToDictionary(group => group.Key, group => (group.Sum(row => row.Remaining), group.Min(row => row.CompletedAt)));
    }
}
