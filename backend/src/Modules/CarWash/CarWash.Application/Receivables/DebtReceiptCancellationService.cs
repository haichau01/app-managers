using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Application.Common;
using CarWash.Domain.Receivables;

namespace CarWash.Application.Receivables;

/// <summary>
/// Huỷ phiếu thu nợ nhập sai (F42; 6.5 quy tắc 4; chỉ chủ tiệm, Api kiểm tra vai trò). Phiếu thu quỹ đi kèm bị loại khỏi quỹ
/// ở ngày của phiếu, nợ tăng lại. Hai máy cùng huỷ: chỉ huỷ một lần (N33).
/// </summary>
public sealed class DebtReceiptCancellationService(
    IUnitOfWork unitOfWork,
    ICarWashRowLocks carWashLocks,
    IDebtReceiptRepository debtReceipts,
    IFundEntryRepository fundEntries,
    ICurrentUser currentUser,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public Task CancelAsync(long debtReceiptId, string reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Mục 5 thiết kế source base: đọc đơn được phân bổ → khoá đơn → khoá phiếu thu nợ → phiếu quỹ → khách, để
                // không chạy đua với huỷ hoá đơn (6.5 quy tắc 4)
                var orderIds = await debtReceipts.ListAllocatedOrderIdsAsync(debtReceiptId, transactionToken)
                    ?? throw DebtErrors.ReceiptNotFound();
                await carWashLocks.LockOrdersAsync(orderIds, transactionToken);
                await carWashLocks.LockDebtReceiptAsync(debtReceiptId, transactionToken);
                var receipt = await debtReceipts.FindForChangeAsync(debtReceiptId, transactionToken) ?? throw DebtErrors.ReceiptNotFound();
                var fundEntryId = await fundEntries.FindIdByDebtReceiptAsync(receipt.Id, transactionToken)
                    ?? throw new InvalidOperationException($"Phiếu thu nợ {receipt.Code} thiếu phiếu thu quỹ.");
                await carWashLocks.LockFundEntriesAsync([fundEntryId], transactionToken);
                await carWashLocks.LockCustomerAsync(receipt.CustomerId, transactionToken);

                var cancelledOrderIds = await debtReceipts.ListCancelledOrderIdsAsync(orderIds, transactionToken);
                var now = timeProvider.GetUtcNow();
                var userId = currentUser.UserId ?? throw new InvalidOperationException("Huỷ phiếu thu nợ chỉ làm từ app khi đã đăng nhập.");
                receipt.Cancel(userId, reason, cancelledOrderIds, now);
                var fundEntry = (await fundEntries.ListForChangeAsync([fundEntryId], transactionToken)).Single();
                fundEntry.CancelWithDebtReceipt(userId, reason, now);

                auditLogger.Log(
                    ReceivablesAudit.CancelDebtReceiptAction,
                    ReceivablesAudit.DebtReceiptsTable,
                    receipt.Id,
                    new { Status = DocumentStatuses.Active },
                    new { receipt.Code, Status = DocumentStatuses.Cancelled, receipt.CancelReason, receipt.Amount });
            },
            cancellationToken);
}
