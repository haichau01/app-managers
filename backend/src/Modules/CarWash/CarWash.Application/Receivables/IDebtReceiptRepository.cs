using CarWash.Domain.Receivables;

namespace CarWash.Application.Receivables;

/// <summary>Ghi, nạp phiếu thu nợ và số còn nợ của hoá đơn trong transaction thu nợ, huỷ phiếu (F42).</summary>
public interface IDebtReceiptRepository
{
    void Add(DebtReceipt receipt);

    /// <summary>Phiếu đã ghi bằng mã chống trùng này, kèm phân bổ; trống nếu chưa có. Gọi sau khi khoá mã.</summary>
    Task<DebtReceipt?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Id các hoá đơn còn nợ của khách. Đọc trước khi khoá đơn, nên đọc lại số nợ sau khi khoá.</summary>
    Task<IReadOnlyList<long>> ListOwedOrderIdsAsync(long customerId, CancellationToken cancellationToken);

    /// <summary>Số còn nợ (6.5 quy tắc 1) của các hoá đơn trong <paramref name="orderIds"/> thuộc khách, chỉ hoá đơn còn nợ.</summary>
    Task<IReadOnlyList<InvoiceDebt>> ListInvoiceDebtsAsync(long customerId, IReadOnlyCollection<long> orderIds, CancellationToken cancellationToken);

    /// <summary>Tổng còn nợ của khách (6.5 quy tắc 2). Gọi sau khi khoá khách.</summary>
    Task<long> RemainingDebtAsync(long customerId, CancellationToken cancellationToken);

    /// <summary>Id các hoá đơn phiếu này trừ vào; trống nếu không có phiếu. Phân bổ không đổi nên đọc được trước khi khoá.</summary>
    Task<IReadOnlyList<long>?> ListAllocatedOrderIdsAsync(long debtReceiptId, CancellationToken cancellationToken);

    /// <summary>Có theo dõi để sửa, kèm phân bổ. Gọi sau khi khoá phiếu.</summary>
    Task<DebtReceipt?> FindForChangeAsync(long debtReceiptId, CancellationToken cancellationToken);

    /// <summary>Phiếu thu nợ chưa huỷ đã trừ vào hoá đơn, kèm phân bổ, kể cả phiếu trong Thùng rác (F54). Gọi sau khi khoá hoá đơn.</summary>
    Task<IReadOnlyList<DebtReceipt>> ListOfInvoiceAsync(long orderId, CancellationToken cancellationToken);

    /// <summary>Các hoá đơn đã huỷ trong <paramref name="orderIds"/>. Gọi sau khi khoá các hoá đơn.</summary>
    Task<IReadOnlyList<long>> ListCancelledOrderIdsAsync(IReadOnlyCollection<long> orderIds, CancellationToken cancellationToken);

    /// <summary>
    /// Phần tiền thu nợ đã trừ vào hoá đơn ở phiếu còn hiệu lực, để hoàn khi huỷ hoá đơn (6.5 quy tắc 5). Gọi sau khi khoá
    /// hoá đơn: thu nợ và huỷ phiếu thu nợ đều khoá hoá đơn trước, nên không đổi giữa chừng.
    /// </summary>
    Task<IReadOnlyList<CollectedDebt>> ListCollectedDebtsAsync(long orderId, CancellationToken cancellationToken);
}
