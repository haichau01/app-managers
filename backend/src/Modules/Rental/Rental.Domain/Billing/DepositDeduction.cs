using Rental.Domain.Cashbook;

namespace Rental.Domain.Billing;

/// <summary>
/// Trừ cọc vào các hoá đơn còn nợ khi trả phòng (PF11, 17.5 quy tắc 17, mục 17.9, tru_coc). Không có phiếu quỹ: tiền đã nằm trong quỹ từ
/// lúc nhận cọc. Chỉ huỷ cùng lần trả phòng (quy tắc 20).
/// </summary>
public sealed class DepositDeduction
{
    private readonly List<BillAllocation> _billAllocations = [];

    private DepositDeduction()
    {
    }

    /// <param name="debts">Các hoá đơn còn nợ của hợp đồng, gồm hoá đơn cuối.</param>
    public static DepositDeduction Create(long leaseId, long amount, IReadOnlyList<BillDebt> debts, DateTimeOffset now)
    {
        var deduction = new DepositDeduction
        {
            LeaseId = leaseId,
            Amount = amount,
            Status = FundEntryStatus.Active,
            CreatedAt = now,
            UpdatedAt = now,
        };
        deduction._billAllocations.AddRange(BillAllocation.SplitOldestFirst(amount, [.. debts.OrderBy(debt => debt.Period)], now));
        return deduction;
    }

    public long Id { get; private set; }

    public long LeaseId { get; private set; }

    public long Amount { get; private set; }

    public FundEntryStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<BillAllocation> BillAllocations => _billAllocations;

    public void Cancel(DateTimeOffset now)
    {
        Status = FundEntryStatus.Cancelled;
        UpdatedAt = now;
    }
}
