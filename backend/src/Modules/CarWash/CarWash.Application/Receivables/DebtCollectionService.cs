using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Application.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;

namespace CarWash.Application.Receivables;

/// <summary>
/// Thu nợ ở M22 (F42; 6.5 quy tắc 3; cả hai vai trò). Phiếu thu nợ, phân bổ vào hoá đơn và phiếu thu quỹ ghi trong một
/// transaction. Bấm hoặc gửi lại nhiều lần chỉ ghi một phiếu, không thu quá số còn nợ (NT19).
/// </summary>
public sealed class DebtCollectionService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    ICarWashRowLocks carWashLocks,
    ICustomerRepository customers,
    IDebtReceiptRepository debtReceipts,
    ReceivingFunds receivingFunds,
    IFundEntryRepository fundEntries,
    ICodeGenerator codeGenerator,
    ICurrentUser currentUser,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private const string IdempotencyScope = "car-wash.debt-receipt";

    public Task<DebtReceiptResult> CollectAsync(DebtCollectionInput input, CancellationToken cancellationToken)
    {
        IdempotencyCheck.EnsureValidKey(input.IdempotencyKey);
        var mode = AllocationModes.ToDomain(input.AllocationMode);
        var sent = new SentContent(input.CustomerId, input.PaymentMethodId, input.FundId, input.Received, mode, SelectedOrderId(input, mode));

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await rowLocks.LockIdempotencyKeyAsync(IdempotencyScope, input.IdempotencyKey, transactionToken);
                if (await debtReceipts.FindByIdempotencyKeyAsync(input.IdempotencyKey, transactionToken) is { } recorded)
                {
                    return Replay(sent, recorded);
                }

                // Mục 5 thiết kế source base: đơn (bậc 3) theo id rồi khách (bậc 5); đọc lại số nợ sau khi khoá
                var orderIds = sent.SelectedOrderId is { } orderId
                    ? [orderId]
                    : await debtReceipts.ListOwedOrderIdsAsync(input.CustomerId, transactionToken);
                await carWashLocks.LockOrdersAsync(orderIds, transactionToken);
                await carWashLocks.LockCustomerAsync(input.CustomerId, transactionToken);
                var customer = await customers.FindForChangeAsync(input.CustomerId, transactionToken);
                if (customer is null || customer.BusinessLine != BusinessLine.CarWash)
                {
                    throw CustomerErrors.NotFound();
                }

                await EnsureNoNewOwedInvoiceAsync(customer.Id, sent, orderIds, transactionToken);
                var debts = await debtReceipts.ListInvoiceDebtsAsync(customer.Id, orderIds, transactionToken);
                var fund = (await receivingFunds.ResolveAsync([new ReceivingFundRequest(input.PaymentMethodId, input.FundId)], transactionToken))[0];

                // Bậc 8: mọi mã cấp một lần
                var codes = await codeGenerator.IssueAsync([DebtReceipt.CodePrefix, FundEntry.ReceiptCodePrefix], transactionToken);
                var now = timeProvider.GetUtcNow();
                var userId = CurrentUserId();
                var receipt = DebtReceipt.Collect(
                    codes[0],
                    customer.Id,
                    fund.PaymentMethodId,
                    fund.FundId,
                    fund.IsCash,
                    input.Received,
                    mode,
                    sent.SelectedOrderId,
                    debts,
                    input.IdempotencyKey,
                    userId,
                    now);
                debtReceipts.Add(receipt);

                // Lưu để có id phiếu cho phiếu thu quỹ (9.3: THU_NO trỏ tới phiếu thu nợ) và nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                fundEntries.Add(FundEntry.ForDebtCollection(codes[1], receipt.FundId, receipt.Id, receipt.Amount, receipt.Code, userId, now));
                auditLogger.Log(
                    ReceivablesAudit.CreateDebtReceiptAction,
                    ReceivablesAudit.DebtReceiptsTable,
                    receipt.Id,
                    null,
                    new
                    {
                        receipt.Code,
                        receipt.CustomerId,
                        receipt.Amount,
                        receipt.FundId,
                        input.AllocationMode,
                        Allocations = receipt.Allocations.Select(allocation => new { allocation.OrderId, allocation.Amount }),
                    });
                return Result(receipt);
            },
            cancellationToken);
    }

    // MOT_HOA_DON so cả hoá đơn được chọn; CU_NHAT_TRUOC không so phần chia, vì máy chủ tự tính (mục 5 thiết kế source base)
    private static long? SelectedOrderId(DebtCollectionInput input, AllocationMode mode) =>
        mode == AllocationMode.SingleInvoice
            ? input.OrderId ?? throw new ArgumentException("Api phải kiểm tra MOT_HOA_DON có hoá đơn.", nameof(input))
            : null;

    // Danh sách hoá đơn còn nợ đọc trước khi khoá: huỷ phiếu thu nợ hay bán ghi nợ xong giữa chừng thì có thêm hoá đơn còn
    // nợ chưa khoá. Không khoá thêm đơn sau khi đã khoá khách (ngược thứ tự mục 5), mà báo số nợ đã đổi để M22 tải lại
    private async Task EnsureNoNewOwedInvoiceAsync(long customerId, SentContent sent, IReadOnlyList<long> lockedOrderIds, CancellationToken cancellationToken)
    {
        if (sent.SelectedOrderId is not null)
        {
            return;
        }

        var owedNow = await debtReceipts.ListOwedOrderIdsAsync(customerId, cancellationToken);
        if (owedNow.Except(lockedOrderIds).Any())
        {
            throw DebtErrors.DebtExceeded(await debtReceipts.RemainingDebtAsync(customerId, cancellationToken));
        }
    }

    private static DebtReceiptResult Replay(SentContent sent, DebtReceipt recorded)
    {
        var recordedContent = new SentContent(
            recorded.CustomerId,
            recorded.PaymentMethodId,
            sent.FundId is null ? null : recorded.FundId,
            recorded.CashReceived > 0 ? recorded.CashReceived : recorded.Amount,
            recorded.AllocationMode,
            recorded.AllocationMode == AllocationMode.SingleInvoice ? recorded.Allocations.Single().OrderId : null);
        IdempotencyCheck.EnsureSameContent(sent, recordedContent, recorded.Id, recorded.Code);
        return Result(recorded);
    }

    private static DebtReceiptResult Result(DebtReceipt receipt) => new(receipt.Id, receipt.Code, receipt.Amount, receipt.ChangeAmount);

    private long CurrentUserId() =>
        currentUser.UserId ?? throw new InvalidOperationException("Thu nợ chỉ làm từ app khi đã đăng nhập.");

    private sealed record SentContent(long CustomerId, long PaymentMethodId, long? FundId, long Received, AllocationMode Mode, long? SelectedOrderId);
}
