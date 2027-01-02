using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Sales;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Sales;

internal sealed class OrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public async Task<long?> FindIdByClientOrderIdAsync(string clientOrderId, CancellationToken cancellationToken) =>
        await dbContext.Set<Order>()
            .IgnoreQueryFilters()
            .Where(order => order.ClientOrderId == clientOrderId)
            .Select(order => (long?)order.Id)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<long?> FindIdByPaymentAttemptIdAsync(string paymentAttemptId, CancellationToken cancellationToken) =>
        await dbContext.Set<Order>()
            .IgnoreQueryFilters()
            .Where(order => order.PaymentAttemptId == paymentAttemptId)
            .Select(order => (long?)order.Id)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Order?> FindForChangeAsync(long orderId, CancellationToken cancellationToken) =>
        dbContext.Set<Order>()
            .Include(order => order.Lines)
            .Include(order => order.Payments)
            .SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public Task<Order?> FindIncludingDeletedAsync(long orderId, CancellationToken cancellationToken) =>
        dbContext.Set<Order>()
            .IgnoreQueryFilters()
            .Include(order => order.Lines)
            .Include(order => order.Payments)
            .SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public void Add(Order order) => dbContext.Set<Order>().Add(order);

    public void RemoveLines(IReadOnlyList<OrderLine> lines) => dbContext.Set<OrderLine>().RemoveRange(lines);
}
