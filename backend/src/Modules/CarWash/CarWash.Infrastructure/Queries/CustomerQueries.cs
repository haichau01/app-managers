using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Common;
using CarWash.Application.Receivables;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class CustomerQueries(AppDbContext dbContext) : ICustomerQueries
{
    public async Task<IReadOnlyList<CustomerSummary>> ListAsync(BusinessLine businessLine, string? search, CancellationToken cancellationToken)
    {
        var customers = dbContext.Set<Customer>().AsNoTracking().Where(customer => customer.BusinessLine == businessLine);
        var text = NameRules.Normalize(search);
        if (text.Length > 0)
        {
            // Tên tìm không dấu như M03 (F10); số điện thoại lưu chỉ chữ số; biển số lưu chữ hoa
            var unaccented = DiacriticsRemover.ToUnaccentedLowercase(text);
            var upper = text.ToUpperInvariant();
            customers = customers.Where(customer =>
                customer.UnaccentedName.Contains(unaccented)
                || (customer.Phone != null && customer.Phone.Contains(text))
                || (customer.LicensePlate != null && customer.LicensePlate.Contains(upper)));
        }

        return await customers
            .OrderBy(customer => customer.UnaccentedName)
            .ThenBy(customer => customer.Id)
            .Select(customer => new CustomerSummary(
                customer.Id,
                customer.Name,
                customer.Phone,
                customer.LicensePlate,
                customer.CanOweDebt,
                customer.IsActive))
            .ToListAsync(cancellationToken);
    }

    public Task<CustomerSummary?> FindAsync(long customerId, CancellationToken cancellationToken) =>
        dbContext.Set<Customer>()
            .AsNoTracking()
            .Where(customer => customer.Id == customerId)
            .Select(customer => new CustomerSummary(
                customer.Id,
                customer.Name,
                customer.Phone,
                customer.LicensePlate,
                customer.CanOweDebt,
                customer.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
}
