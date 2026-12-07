using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Đơn chờ xử lý (mục 4.10): nạp để đổi và thêm; danh sách ở <see cref="ISalesQueries"/>.</summary>
public interface IPendingOrderRepository
{
    Task<PendingOrder?> FindByPaymentAttemptIdAsync(string paymentAttemptId, CancellationToken cancellationToken);

    Task<PendingOrder?> FindForChangeAsync(long pendingOrderId, CancellationToken cancellationToken);

    void Add(PendingOrder pendingOrder);
}
