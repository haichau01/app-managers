using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Cashbook;

internal sealed class PaymentMethodRepository(AppDbContext dbContext) : IPaymentMethodRepository
{
    public async Task<IReadOnlyList<PaymentMethod>> ListForChangeAsync(CancellationToken cancellationToken) =>
        await dbContext.Set<PaymentMethod>().NotInTrash().ToListAsync(cancellationToken);

    public void Add(PaymentMethod paymentMethod) => dbContext.Set<PaymentMethod>().Add(paymentMethod);
}
