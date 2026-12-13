using Rental.Domain.Cashbook;

namespace Rental.Domain.Billing;

/// <summary>
/// Phần tiền của một phiếu thu hoặc một lần trừ cọc trả vào một hoá đơn, hoặc của phiếu Trả lại tiền phòng lấy ra khỏi hoá đơn (PF05, PF11,
/// mục 17.9, phan_bo_thu). Chỉ thêm: huỷ phiếu quỹ hoặc huỷ trả phòng thì các phần này hết tính vào Đã thu.
/// </summary>
public sealed class BillAllocation
{
    private BillAllocation()
    {
    }

    /// <summary>Quy tắc 14: trả hoá đơn cũ nhất trước, không thu quá tổng còn nợ.</summary>
    internal static IReadOnlyList<BillAllocation> SplitOldestFirst(long amount, IReadOnlyList<BillDebt> debtsOldestFirst, DateTimeOffset now)
    {
        if (amount <= 0)
        {
            throw CashbookErrors.InvalidAmount();
        }

        var allocations = new List<BillAllocation>();
        var remaining = amount;
        foreach (var debt in debtsOldestFirst.TakeWhile(_ => remaining > 0))
        {
            var paid = Math.Min(remaining, debt.Amount);
            allocations.Add(new BillAllocation { BillId = debt.BillId, Amount = paid, CreatedAt = now });
            remaining -= paid;
        }

        return remaining == 0 ? allocations : throw BillingErrors.DebtExceeded(amount - remaining);
    }

    public long Id { get; private set; }

    /// <summary>Null khi là phần của lần trừ cọc.</summary>
    public long? FundEntryId { get; private set; }

    /// <summary>Null khi là phần của phiếu quỹ.</summary>
    public long? DepositDeductionId { get; private set; }

    public long BillId { get; private set; }

    public long Amount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
