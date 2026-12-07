using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Sales;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Sales;

internal sealed class PendingOrderRepository(AppDbContext dbContext) : IPendingOrderRepository
{
    public Task<PendingOrder?> FindByPaymentAttemptIdAsync(string paymentAttemptId, CancellationToken cancellationToken) =>
        dbContext.Set<PendingOrder>().SingleOrDefaultAsync(pending => pending.PaymentAttemptId == paymentAttemptId, cancellationToken);

    public Task<PendingOrder?> FindForChangeAsync(long pendingOrderId, CancellationToken cancellationToken) =>
        dbContext.Set<PendingOrder>().SingleOrDefaultAsync(pending => pending.Id == pendingOrderId, cancellationToken);

    public void Add(PendingOrder pendingOrder) => dbContext.Set<PendingOrder>().Add(pendingOrder);
}
