using AppManagers.Shared.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Xem một đơn (M04 mở lại, M09; F23), kiểm tra quyền theo ngày của thu ngân ở máy chủ (bảng 2.2, F02).</summary>
public sealed class OrderViewService(ISalesQueries salesQueries, TimeProvider timeProvider)
{
    public const string OrderNotVisibleCode = "ORDER_NOT_VISIBLE";

    public async Task<OrderDetail> GetAsync(long orderId, SalesActor actor, CancellationToken cancellationToken)
    {
        var order = await salesQueries.FindOrderAsync(orderId, cancellationToken) ?? throw SalesErrors.OrderNotFound();
        if (!OrderVisibility.CanSee(actor, order, timeProvider.GetUtcNow()))
        {
            throw new BusinessRuleException(BusinessRuleKind.Forbidden, OrderNotVisibleCode, "Bạn không có quyền xem đơn này.");
        }

        return order;
    }
}
