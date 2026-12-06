using AppManagers.Shared.Common;
using CarWash.Application.Common;

namespace CarWash.Application.Sales;

/// <summary>
/// Danh sách đơn M08 (F21, F22). Thu ngân chỉ xem hôm nay (bảng 2.2): gửi ngày khác thì bị từ chối ở máy chủ, không chỉ ẩn
/// bộ chọn thời gian.
/// </summary>
public sealed class OrderListService(ISalesQueries salesQueries, TimeProvider timeProvider)
{
    public Task<OrderListPage> ListAsync(OrderListFilter filter, SalesActor actor, CancellationToken cancellationToken)
    {
        var today = VietnamClock.DateOf(timeProvider.GetUtcNow());
        var period = ReportPeriod.Create(filter.From, filter.To, today);

        if (!actor.IsOwner && (period.From != today || period.To != today))
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Forbidden,
                OrderViewService.OrderNotVisibleCode,
                "Thu ngân chỉ xem đơn hôm nay.");
        }

        return salesQueries.ListOrdersAsync(filter, cashierToday: actor.IsOwner ? null : today, cancellationToken);
    }
}
