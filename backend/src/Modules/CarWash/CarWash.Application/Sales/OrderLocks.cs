using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Bậc 1 và 3 của thứ tự khoá cho Lưu tạm và thanh toán: khoá mã chống trùng của đơn, rồi khoá đơn đã có (FOR UPDATE).
/// Đơn mới chưa có dòng nên khoá theo mã (mục 5 thiết kế source base).
/// </summary>
public sealed class OrderLocks(IRowLocks rowLocks, ICarWashRowLocks carWashLocks, IOrderRepository orders)
{
    public const string OrderIdempotencyScope = "car-wash.order";

    /// <returns>Đơn có mã chống trùng này, đã khoá; trống nếu chưa có.</returns>
    public async Task<Order?> LockByClientOrderIdAsync(string clientOrderId, CancellationToken transactionToken)
    {
        // Mã chống trùng do app sinh (4.3); dạng UUID để hai máy không trùng nhau
        if (!Guid.TryParseExact(clientOrderId, "D", out _))
        {
            throw SalesErrors.InvalidClientOrderId();
        }

        await rowLocks.LockIdempotencyKeyAsync(OrderIdempotencyScope, clientOrderId, transactionToken);
        if (await orders.FindIdByClientOrderIdAsync(clientOrderId, transactionToken) is not { } orderId)
        {
            return null;
        }

        await carWashLocks.LockOrderAsync(orderId, transactionToken);
        return await orders.FindForChangeAsync(orderId, transactionToken);
    }
}
