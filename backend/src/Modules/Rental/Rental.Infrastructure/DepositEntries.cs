using Rental.Domain.Cashbook;

namespace Rental.Infrastructure;

internal static class DepositEntries
{
    /// <summary>Phiếu Nhận cọc còn hiệu lực của hợp đồng: cộng lại là cọc đang giữ (17.5 quy tắc 19).</summary>
    public static IQueryable<FundEntry> HeldDepositOf(this IQueryable<FundEntry> entries, long leaseId) =>
        entries.Where(entry =>
            entry.LeaseId == leaseId && entry.Kind == FundEntryKind.DepositIn && entry.Status == FundEntryStatus.Active);
}
