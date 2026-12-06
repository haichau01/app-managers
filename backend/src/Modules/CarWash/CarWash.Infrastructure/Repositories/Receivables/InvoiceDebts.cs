using AppManagers.Infrastructure.Persistence;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;

namespace CarWash.Infrastructure.Repositories.Receivables;

/// <summary>
/// Còn nợ của hoá đơn = ghi nợ lúc bán − đã thu nợ ở phiếu còn hiệu lực (6.5 quy tắc 1; phải trả − đã trả lúc bán bằng ghi nợ
/// lúc bán, 9.3). Hoá đơn đã huỷ không còn nợ. Một chỗ tính cho thu nợ, huỷ phiếu và các màn xem nợ.
/// </summary>
internal static class InvoiceDebts
{
    /// <summary>Hoá đơn còn nợ của một khách.</summary>
    public static IQueryable<InvoiceDebtRow> Of(AppDbContext dbContext, long customerId) =>
        Owed(dbContext, dbContext.Set<Order>().Where(order => order.CustomerId == customerId));

    /// <summary>Hoá đơn còn nợ của mọi khách trong mảng.</summary>
    public static IQueryable<InvoiceDebtRow> All(AppDbContext dbContext, BusinessLine businessLine) =>
        Owed(dbContext, dbContext.Set<Order>().Where(order => order.CustomerId != null && order.BusinessLine == businessLine));

    private static IQueryable<InvoiceDebtRow> Owed(AppDbContext dbContext, IQueryable<Order> orders) =>
        orders
            .Where(order => order.Status == OrderStatus.Completed && order.DebtAmount > 0)
            .Select(order => new InvoiceDebtRow
            {
                CustomerId = order.CustomerId!.Value,
                OrderId = order.Id,
                CompletedAt = order.CompletedAt!.Value,
                Remaining = order.DebtAmount - (dbContext.Set<DebtAllocation>()
                    .Where(allocation => allocation.OrderId == order.Id
                        && dbContext.Set<DebtReceipt>().Any(receipt => receipt.Id == allocation.DebtReceiptId && receipt.Status == DocumentStatus.Active))
                    .Sum(allocation => (long?)allocation.Amount) ?? 0),
            })
            .Where(debt => debt.Remaining > 0);

    internal sealed class InvoiceDebtRow
    {
        public long CustomerId { get; init; }

        public long OrderId { get; init; }

        public DateTimeOffset CompletedAt { get; init; }

        public long Remaining { get; init; }
    }
}
