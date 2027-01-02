using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Domain.Receivables;

/// <summary>Phiếu thu nợ (mục 9.3, phieu_thu_no). Số tiền bằng tổng các phân bổ.</summary>
public sealed class DebtReceipt
{
    private DebtReceipt()
    {
    }

    public const string CodePrefix = "TN";

    private readonly List<DebtAllocation> _allocations = [];

    /// <summary>
    /// Thu nợ (F42; 6.5 quy tắc 3). Trừ vào hoá đơn cũ nhất trước, hoặc vào một hoá đơn. Tiền mặt khách đưa dư thì thối lại,
    /// chỉ ghi số thực giữ; khoản khác không được vượt số nợ. Mã TN, quỹ đã chọn sẵn; <paramref name="debts"/> là các hoá đơn
    /// còn nợ của khách, đã khoá.
    /// </summary>
    /// <param name="received">Tiền mặt khách đưa, hoặc số tiền chuyển.</param>
    public static DebtReceipt Collect(
        string code,
        long customerId,
        long paymentMethodId,
        long fundId,
        bool isCash,
        long received,
        AllocationMode allocationMode,
        long? selectedOrderId,
        IReadOnlyList<InvoiceDebt> debts,
        string idempotencyKey,
        long createdById,
        DateTimeOffset now)
    {
        if (received is <= 0 or > FundEntry.MaxManualAmount)
        {
            throw DebtErrors.InvalidAmount();
        }

        var targets = allocationMode == AllocationMode.SingleInvoice
            ? [.. debts.Where(debt => debt.OrderId == selectedOrderId)]
            : debts.OrderBy(debt => debt.CompletedAt).ThenBy(debt => debt.OrderId).ToList();
        var owed = targets.Sum(debt => debt.Remaining);
        var amount = isCash ? Math.Min(received, owed) : received;
        if (amount == 0 || amount > owed)
        {
            throw DebtErrors.DebtExceeded(owed);
        }

        var receipt = new DebtReceipt
        {
            Code = code,
            CustomerId = customerId,
            PaymentMethodId = paymentMethodId,
            FundId = fundId,
            Amount = amount,
            CashReceived = isCash ? received : 0,
            ChangeAmount = isCash ? received - amount : 0,
            OccurredAt = now,
            CreatedById = createdById,
            Status = DocumentStatus.Active,
            IdempotencyKey = idempotencyKey,
            AllocationMode = allocationMode,
            CreatedAt = now,
            UpdatedAt = now,
        };
        receipt.Allocate(targets, now);
        return receipt;
    }

    public IReadOnlyList<DebtAllocation> Allocations => _allocations;

    /// <summary>
    /// Huỷ phiếu thu nợ nhập sai (6.5 quy tắc 4; chỉ chủ tiệm): nợ tăng lại. Không huỷ được nếu phiếu đã trừ vào một hoá đơn đã
    /// huỷ, vì tiền đó đã hoàn khi huỷ hoá đơn. Use case khoá các hoá đơn và phiếu rồi mới gọi.
    /// </summary>
    /// <param name="cancelledOrderIds">Các hoá đơn đã huỷ trong số hoá đơn phiếu này trừ vào.</param>
    public void Cancel(long cancelledById, string reason, IReadOnlyCollection<long> cancelledOrderIds, DateTimeOffset now)
    {
        if (Status == DocumentStatus.Cancelled)
        {
            throw DebtErrors.ReceiptAlreadyCancelled();
        }

        if (_allocations.Any(allocation => cancelledOrderIds.Contains(allocation.OrderId)))
        {
            throw DebtErrors.ReceiptOnCancelledInvoice();
        }

        CancelReason = CancelReasons.RequireForDocument(reason);
        Status = DocumentStatus.Cancelled;
        CancelledById = cancelledById;
        CancelledAt = now;
        UpdatedAt = now;
    }

    /// <summary>Theo hoá đơn vào Thùng rác (F54): như chưa từng có phiếu, khác với huỷ.</summary>
    public void MoveToTrash(DateTimeOffset now)
    {
        DeletedAt = now;
        UpdatedAt = now;
    }

    public void RestoreFromTrash(DateTimeOffset now)
    {
        DeletedAt = null;
        UpdatedAt = now;
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public long CustomerId { get; private set; }

    public long PaymentMethodId { get; private set; }

    public long FundId { get; private set; }

    public long Amount { get; private set; }

    public long CashReceived { get; private set; }

    public long ChangeAmount { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public long CreatedById { get; private set; }

    public DocumentStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Lúc vào Thùng rác cùng hoá đơn (F54); trống là chưa xoá.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public string IdempotencyKey { get; private set; } = null!;

    public AllocationMode AllocationMode { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private void Allocate(IReadOnlyList<InvoiceDebt> targets, DateTimeOffset now)
    {
        var left = Amount;
        foreach (var target in targets)
        {
            var part = Math.Min(left, target.Remaining);
            if (part > 0)
            {
                _allocations.Add(DebtAllocation.Create(target.OrderId, part, now));
                left -= part;
            }
        }
    }
}
