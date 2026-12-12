using AppManagers.Infrastructure.Persistence;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;

namespace Rental.Infrastructure;

/// <summary>Cọc đang giữ của từng hợp đồng = nhận cọc − đã trừ − đã trả, không tính phần đã huỷ (17.5 quy tắc 19). Một chỗ tính duy nhất.</summary>
internal static class DepositBalances
{
    public static IQueryable<DepositBalance> Of(AppDbContext dbContext) =>
        dbContext.Set<Lease>().Select(lease => new DepositBalance
        {
            LeaseId = lease.Id,
            Held = dbContext.Set<FundEntry>()
                    .Where(entry => entry.LeaseId == lease.Id
                        && entry.Status == FundEntryStatus.Active
                        && (entry.Kind == FundEntryKind.DepositIn || entry.Kind == FundEntryKind.DepositOut))
                    .Sum(entry => entry.Direction == FundDirection.In ? entry.Amount : -entry.Amount)
                - dbContext.Set<DepositDeduction>()
                    .Where(deduction => deduction.LeaseId == lease.Id && deduction.Status == FundEntryStatus.Active)
                    .Sum(deduction => deduction.Amount),
        });

    internal sealed class DepositBalance
    {
        public long LeaseId { get; init; }

        public long Held { get; init; }
    }
}
