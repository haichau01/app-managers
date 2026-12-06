using AppManagers.Shared.Common;
using CarWash.Application.Common;
using CarWash.Application.Sales;

namespace CarWash.Application.Reports;

/// <summary>Số liệu M02 (F35). <see cref="OldestDrafts"/>: tối đa 5 đơn đang chờ lâu nhất.</summary>
public sealed record Overview(
    DateOnly From,
    DateOnly To,
    long NetRevenue,
    int InvoiceCount,
    long AverageOrderValue,
    int DraftCount,
    IReadOnlyList<OrderListItem> OldestDrafts);

/// <summary>
/// Tổng quan M02 (F35), cả hai vai trò. Lấy cùng truy vấn với M08 nên số hôm nay luôn khớp M08; thu ngân chỉ xem hôm nay như
/// M08 (bảng 2.2).
/// </summary>
public sealed class OverviewService(OrderListService orderList)
{
    private const int OldestDraftCount = 5;

    public async Task<Overview> GetAsync(DateOnly from, DateOnly to, SalesActor actor, CancellationToken cancellationToken)
    {
        var invoices = await orderList.ListAsync(
            new OrderListFilter(OrderListTabs.Invoices, from, to, Search: null, PaymentMethodId: null, new PageRequest(1, 1)),
            actor,
            cancellationToken);
        var drafts = await orderList.ListAsync(
            new OrderListFilter(OrderListTabs.Drafts, from, to, Search: null, PaymentMethodId: null, new PageRequest(1, OldestDraftCount)),
            actor,
            cancellationToken);

        var revenue = invoices.Summary.Amount;
        var count = invoices.Summary.Count;
        return new Overview(from, to, revenue, count, AverageOrderValue(revenue, count), drafts.Summary.Count, drafts.Items);
    }

    // 6.1 quy tắc 19: doanh thu thuần ÷ số hoá đơn, làm tròn; không có hoá đơn thì 0đ
    private static long AverageOrderValue(long revenue, int count) =>
        count == 0 ? 0 : MoneyRounding.ToWholeDong((decimal)revenue / count);
}
