using AppManagers.Shared.Abstractions;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Lưu tạm và lưu tạm lại (F14; mục 4.3, N32). Cùng mã chống trùng: nội dung giống hệt là gửi lại, coi như thành công;
/// khác nội dung là một lần sửa, đúng phiên bản thì lưu, sai thì từ chối. Đơn đã hoàn tất hoặc đã huỷ thì từ chối.
/// </summary>
public sealed class SaveDraftHandler(
    IUnitOfWork unitOfWork,
    OrderLocks orderLocks,
    DraftContentBuilder contentBuilder,
    IOrderRepository orders,
    ICodeGenerator codeGenerator,
    TimeProvider timeProvider)
{
    /// <returns>Id của đơn đã lưu.</returns>
    public Task<long> HandleAsync(OrderInput input, SalesActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var order = await orderLocks.LockByClientOrderIdAsync(input.ClientOrderId, transactionToken);
                if (order is not null && order.Status != OrderStatus.Draft)
                {
                    throw SalesErrors.OrderNotDraft(OrderStatuses.From(order.Status));
                }

                var content = await contentBuilder.BuildAsync(input, order, transactionToken);
                var now = timeProvider.GetUtcNow();
                if (order is null)
                {
                    return await CreateAsync(input, content, actor, now, transactionToken);
                }

                // N32: gửi lại đúng nội dung đã lưu thì coi là thành công, không tăng phiên bản
                if (order.HasSameContent(content))
                {
                    return order.Id;
                }

                if (input.ExpectedVersion != order.Version)
                {
                    throw SalesErrors.OrderVersionConflict(order.Id);
                }

                orders.RemoveLines(order.ReplaceDraft(content, now));
                return order.Id;
            },
            cancellationToken);

    private async Task<long> CreateAsync(OrderInput input, DraftContent content, SalesActor actor, DateTimeOffset now, CancellationToken transactionToken)
    {
        // App chưa từng lưu mà gửi phiên bản là lỗi phía app: không có đơn để sửa
        if (input.ExpectedVersion is not null)
        {
            throw SalesErrors.OrderVersionConflict();
        }

        // Bậc 8: cấp mã sau mọi khoá khác
        var codes = await codeGenerator.IssueAsync([Order.OrderCodePrefix], transactionToken);
        var order = Order.CreateDraft(codes[0], input.ClientOrderId, content, actor.UserId, now);
        orders.Add(order);
        await unitOfWork.SaveChangesAsync(transactionToken);
        return order.Id;
    }
}
