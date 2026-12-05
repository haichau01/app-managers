using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Receivables;
using CarWash.Domain.Receivables;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Receivables;

internal sealed class CustomerRepository(AppDbContext dbContext) : ICustomerRepository
{
    public Task<Customer?> FindForChangeAsync(long customerId, CancellationToken cancellationToken) =>
        dbContext.Set<Customer>().SingleOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);

    public void Add(Customer customer) => dbContext.Set<Customer>().Add(customer);
}
