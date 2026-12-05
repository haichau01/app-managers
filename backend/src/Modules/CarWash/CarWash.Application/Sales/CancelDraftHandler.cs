using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Huỷ đơn lưu tạm (4.4; cả hai vai trò, bảng 2.2): lý do không bắt buộc, không đụng quỹ và doanh thu.
/// Máy khác đã huỷ thì trả trạng thái hiện tại, không ghi thêm; đã thu tiền thì từ chối.
/// </summary>
public sealed class CancelDraftHandler(
    IUnitOfWork unitOfWork,
    ICarWashRowLocks carWashLocks,
    IOrderRepository orders,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public const string CancelDraftAction = "CANCEL_DRAFT_ORDER";
    public const string OrdersTable = "orders";

    public Task HandleAsync(long orderId, string? reason, SalesActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await carWashLocks.LockOrderAsync(orderId, transactionToken);
                var order = await orders.FindForChangeAsync(orderId, transactionToken) ?? throw SalesErrors.OrderNotFound();
                if (order.Status == OrderStatus.Cancelled)
                {
                    return;
                }

                if (order.Status != OrderStatus.Draft)
                {
                    throw SalesErrors.OrderNotDraft(OrderStatuses.From(order.Status));
                }

                order.CancelDraft(actor.UserId, reason, timeProvider.GetUtcNow());
                auditLogger.Log(CancelDraftAction, OrdersTable, order.Id, null, new { order.OrderCode, order.CancelReason });
            },
            cancellationToken);
}
