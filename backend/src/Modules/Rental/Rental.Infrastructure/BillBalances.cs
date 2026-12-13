using AppManagers.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;

namespace Rental.Infrastructure;

/// <summary>
/// Đã thu, đã trừ cọc và còn nợ của từng hoá đơn (17.5 quy tắc 12): chỉ tính phiếu thu, lần trừ cọc còn hiệu lực; hoá đơn đã huỷ không còn nợ.
/// Hoá đơn cuối tính cả phiếu thu của hoá đơn tháng nó thay thế, trừ phần trả lại khách (quy tắc 17a). Một chỗ tính cho thu tiền và mọi màn xem nợ.
/// </summary>
internal static class BillBalances
{
    public static IQueryable<BillBalance> Of(AppDbContext dbContext) =>
        dbContext.Set<Bill>()
            .Select(bill => new
            {
                Bill = bill,
                Received = dbContext.Set<BillAllocation>()
                    .Where(allocation => allocation.BillId == bill.Id || allocation.BillId == bill.ReplacedBillId)
                    .Join(
                        dbContext.Set<FundEntry>().Where(entry => entry.Status == FundEntryStatus.Active),
                        allocation => allocation.FundEntryId,
                        entry => (long?)entry.Id,
                        (allocation, entry) => entry.Direction == FundDirection.In ? allocation.Amount : -allocation.Amount)
                    .Sum(),
                Deducted = dbContext.Set<BillAllocation>()
                    .Where(allocation => allocation.BillId == bill.Id
                        && dbContext.Set<DepositDeduction>().Any(deduction =>
                            deduction.Id == allocation.DepositDeductionId && deduction.Status == FundEntryStatus.Active))
                    .Sum(allocation => allocation.Amount),
            })
            .Select(row => new BillBalance
            {
                BillId = row.Bill.Id,
                LeaseId = row.Bill.LeaseId,
                Period = row.Bill.Period,
                PaidAmount = row.Received + row.Deducted,
                DepositDeducted = row.Deducted,
                DebtAmount = row.Bill.Status == BillStatus.Active ? row.Bill.TotalAmount - row.Received - row.Deducted : 0,
            });

    internal sealed class BillBalance
    {
        public long BillId { get; init; }

        public long LeaseId { get; init; }

        public DateOnly Period { get; init; }

        /// <summary>Gồm cả phần trừ cọc.</summary>
        public long PaidAmount { get; init; }

        public long DepositDeducted { get; init; }

        public long DebtAmount { get; init; }
    }
}
