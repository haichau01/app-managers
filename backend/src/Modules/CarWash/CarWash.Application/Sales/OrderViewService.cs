using AppManagers.Shared.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Xem một đơn (M04 mở lại, M09; F23), kiểm tra quyền theo ngày của thu ngân ở máy chủ (bảng 2.2, F02).</summary>
public sealed class OrderViewService(ISalesQueries salesQueries, TimeProvider timeProvider)
{
    public const string OrderNotVisibleCode = "ORDER_NOT_VISIBLE";

    public async Task<OrderDetail> GetAsync(long orderId, SalesActor actor, CancellationToken cancellationToken)
    {
        var order = await FindAsync(orderId, cancellationToken);
        return OrderVisibility.CanSee(actor, order, timeProvider.GetUtcNow()) ? order : throw NotVisible();
    }

    /// <summary>
    /// Hoá đơn trả về sau khi thanh toán. Gửi lại sang ngày sau (mạng chậm qua 0 giờ): người đã thu vẫn nhận đủ hoá đơn,
    /// để không thu tiền lần nữa (T40, mục 4.3 bước 2).
    /// </summary>
    public async Task<OrderDetail> GetCheckoutResultAsync(CheckoutResult result, SalesActor actor, CancellationToken cancellationToken)
    {
        var order = await FindAsync(result.OrderId, cancellationToken);
        var isOwnCollection = order.CollectedById == actor.UserId;
        return isOwnCollection || OrderVisibility.CanSee(actor, order, timeProvider.GetUtcNow()) ? order : throw NotVisible();
    }

    private static BusinessRuleException NotVisible() =>
        new(BusinessRuleKind.Forbidden, OrderNotVisibleCode, "Bạn không có quyền xem đơn này.");

    private async Task<OrderDetail> FindAsync(long orderId, CancellationToken cancellationToken) =>
        await salesQueries.FindOrderAsync(orderId, cancellationToken) ?? throw SalesErrors.OrderNotFound();
}
