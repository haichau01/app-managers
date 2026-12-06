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
    public static IQueryable<InvoiceDebtRow> Of(AppDbContext dbContext, long customerId) =>
        dbContext.Set<Order>()
            .Where(order => order.CustomerId == customerId && order.Status == OrderStatus.Completed && order.DebtAmount > 0)
            .Select(order => new InvoiceDebtRow
            {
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
        public long OrderId { get; init; }

        public DateTimeOffset CompletedAt { get; init; }

        public long Remaining { get; init; }
    }
}
