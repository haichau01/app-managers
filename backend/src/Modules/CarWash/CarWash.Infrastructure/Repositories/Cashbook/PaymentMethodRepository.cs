using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;

namespace CarWash.Infrastructure.Repositories.Cashbook;

internal sealed class PaymentMethodRepository(AppDbContext dbContext) : IPaymentMethodRepository
{
    public void Add(PaymentMethod paymentMethod) => dbContext.Set<PaymentMethod>().Add(paymentMethod);
}
