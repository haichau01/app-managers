using AppManagers.Shared.Common;

namespace CarWash.Application.Sales;

/// <summary>
/// Danh sách đơn M08 (F21, F22). Thu ngân chỉ xem hôm nay (bảng 2.2): gửi ngày khác thì bị từ chối ở máy chủ, không chỉ ẩn
/// bộ chọn thời gian.
/// </summary>
public sealed class OrderListService(ISalesQueries salesQueries, TimeProvider timeProvider)
{
    public const string InvalidDateRangeCode = "INVALID_DATE_RANGE";

    // Ngày quá xa đổi sang giờ UTC thì vượt giới hạn của DateTimeOffset; tiệm chưa có đơn nào trước năm này
    private static readonly DateOnly EarliestDate = new(2000, 1, 1);

    public Task<OrderListPage> ListAsync(OrderListFilter filter, SalesActor actor, CancellationToken cancellationToken)
    {
        var today = VietnamClock.DateOf(timeProvider.GetUtcNow());

        // M18: từ ngày không sau đến ngày, không chọn ngày tương lai
        if (filter.From < EarliestDate || filter.From > filter.To || filter.To > today)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidDateRangeCode,
                "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc, và không chọn ngày tương lai.");
        }

        if (!actor.IsOwner && (filter.From != today || filter.To != today))
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Forbidden,
                OrderViewService.OrderNotVisibleCode,
                "Thu ngân chỉ xem đơn hôm nay.");
        }

        return salesQueries.ListOrdersAsync(filter, cashierToday: actor.IsOwner ? null : today, cancellationToken);
    }
}
