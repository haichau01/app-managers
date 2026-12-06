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
}
