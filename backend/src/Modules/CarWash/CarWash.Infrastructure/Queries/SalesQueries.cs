using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using CarWash.Application.Catalog;
using CarWash.Application.Sales;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class SalesQueries(AppDbContext dbContext) : ISalesQueries
{
    public async Task<OrderDetail?> FindOrderAsync(long orderId, CancellationToken cancellationToken)
    {
        var order = await dbContext.Set<Order>().AsNoTracking().SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var lines = await dbContext.Set<OrderLine>()
            .AsNoTracking()
            .Where(line => line.OrderId == orderId)
            .OrderBy(line => line.SortOrder)
            .Join(
                dbContext.Set<Product>(),
                line => line.ProductId,
                product => product.Id,
                (line, product) => new { Line = line, product.AllowsFractionalQuantity, product.RequiresPriceAtSale })
            .ToListAsync(cancellationToken);
        var payments = await dbContext.Set<Payment>()
            .AsNoTracking()
            .Where(payment => payment.OrderId == orderId)
            .OrderBy(payment => payment.Id)
            .Join(dbContext.Set<Fund>(), payment => payment.FundId, fund => fund.Id, (payment, fund) =>
                new PaymentDetail(payment.Id, payment.PaymentMethodName, fund.Id, fund.Name, payment.Amount))
            .ToListAsync(cancellationToken);
        var names = await UserNamesAsync([order.CreatedById, order.CollectedById, order.CancelledById], cancellationToken);

        return new OrderDetail(
            order.Id,
            order.OrderCode,
            order.InvoiceCode,
            OrderStatuses.From(order.Status),
            order.Version,
            order.LicensePlate,
            order.CustomerName,
            order.CustomerPhone,
            order.TotalListAmount,
            order.TotalLineAmount,
            DiscountTypes.From(order.OrderDiscountType),
            order.OrderDiscountPercent,
            order.OrderDiscountAmount,
            order.AmountDue,
            order.CashReceived,
            order.ChangeAmount,
            order.CreatedAt,
            names[order.CreatedById],
            order.CompletedAt,
            order.CollectedById,
            NameOf(names, order.CollectedById),
            order.CancelledAt,
            NameOf(names, order.CancelledById),
            order.CancelReason,
            order.RecreatedFromOrderId,
            [.. lines.Select(row => new OrderLineDetail(
                row.Line.Id,
                row.Line.ProductId,
                row.Line.ProductCode,
                row.Line.ProductName,
                row.Line.Unit,
                row.Line.CategoryName,
                row.Line.Quantity,
                row.Line.UnitPrice,
                LineDiscountTypes.From(row.Line.DiscountType),
                row.Line.DiscountAmount,
                row.Line.DiscountPercent,
                row.Line.DiscountedPrice,
                row.Line.ListAmount,
                row.Line.LineAmount,
                row.Line.AllocatedOrderDiscount,
                row.Line.NetRevenue,
                row.Line.Note,
                row.AllowsFractionalQuantity,
                row.RequiresPriceAtSale))],
            payments);
    }

    private static string? NameOf(Dictionary<long, string> names, long? userId) => userId is { } id ? names[id] : null;

    // Mục 3.2: mọi chỗ ghi người dùng họ tên đầy đủ
    private async Task<Dictionary<long, string>> UserNamesAsync(IEnumerable<long?> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.OfType<long>().Distinct().ToList();
        var users = await dbContext.Set<User>()
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.LastName, user.FirstName })
            .ToListAsync(cancellationToken);
        return users.ToDictionary(user => user.Id, user => User.ComposeFullName(user.LastName, user.FirstName));
    }
}
