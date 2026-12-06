using AppManagers.Shared.Common;

namespace CarWash.Application.Sales;

/// <summary>
/// Thu ngân xem được đơn nào (bảng 2.2): mọi đơn lưu tạm; hoá đơn hoàn tất hôm nay; hoá đơn bán và huỷ trong hôm nay;
/// đơn lưu tạm huỷ hôm nay. Chủ tiệm xem mọi đơn. "Hôm nay" theo giờ Việt Nam.
/// Danh sách M08 lọc cùng quy tắc bằng SQL ở <c>SalesQueries.ListOrdersAsync</c>: sửa ở đây thì sửa cả ở đó.
/// </summary>
public static class OrderVisibility
{
    public static bool CanSee(SalesActor actor, OrderDetail order, DateTimeOffset now)
    {
        if (actor.IsOwner)
        {
            return true;
        }

        var today = VietnamClock.DateOf(now);
        return order.Status switch
        {
            OrderStatuses.Draft => true,
            OrderStatuses.Completed => IsToday(order.CompletedAt, today),
            OrderStatuses.Cancelled => IsToday(order.CancelledAt, today)
                && (order.CompletedAt is null || IsToday(order.CompletedAt, today)),
            _ => false,
        };
    }

    private static bool IsToday(DateTimeOffset? instant, DateOnly today) =>
        instant is { } value && VietnamClock.DateOf(value) == today;
}
