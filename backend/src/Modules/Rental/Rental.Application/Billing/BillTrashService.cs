using AppManagers.Shared.Abstractions;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Records;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;

namespace Rental.Application.Billing;

/// <summary>
/// Thùng rác của hoá đơn phòng (PF26, mục 17.9; chỉ cấp cao nhất và quản trị, Api kiểm tra vai trò). Xoá thì doanh thu, phiếu
/// thu và nợ như chưa từng có hoá đơn. Khôi phục được trong 30 ngày. Khoá khu là khoá mọi hoá đơn, phiếu của khu.
/// </summary>
public sealed class BillTrashService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    IBillingRepository billing,
    ICurrentUser currentUser,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    /// <param name="confirmedCode">Mã hoá đơn người dùng gõ lại.</param>
    public Task MoveToTrashAsync(long propertyId, long billId, string? confirmedCode, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (bill, roomCode, lease) = await LockAsync(propertyId, billId, transactionToken);
                if (bill.DeletedAt is not null)
                {
                    // Gửi lại khi mạng chậm: đã xoá rồi thì thôi
                    return;
                }

                if (!string.Equals(confirmedCode?.Trim(), bill.Code, StringComparison.OrdinalIgnoreCase))
                {
                    throw BillingErrors.BillCodeMismatch();
                }

                EnsureLeaseActive(lease);
                var entries = await billing.ListFundEntriesOfBillAsync(billId, transactionToken);
                if (entries.FirstOrDefault(entry => entry.BillAllocations.Any(allocation => allocation.BillId != billId)) is { } shared)
                {
                    throw BillingErrors.BillSharesReceipt(shared.Code);
                }

                var now = timeProvider.GetUtcNow();
                bill.MoveToTrash(
                    currentUser.UserId ?? throw new InvalidOperationException("Hoá đơn chỉ xoá từ app khi đã đăng nhập."), now);
                foreach (var entry in entries)
                {
                    entry.MoveToTrash(now);
                }

                auditLogger.Log(propertyId, RentalAudit.TrashBill, RentalAudit.BillsTable, billId, ValuesOf(bill, roomCode, entries), null);
            },
            cancellationToken);

    public Task RestoreAsync(long propertyId, long billId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (bill, roomCode, lease) = await LockAsync(propertyId, billId, transactionToken);
                if (bill.DeletedAt is not { } deletedAt)
                {
                    return;
                }

                EnsureLeaseActive(lease);
                if (bill.Status == BillStatus.Active)
                {
                    await EnsureStillValidAsync(bill, deletedAt, transactionToken);
                }

                var now = timeProvider.GetUtcNow();
                bill.RestoreFromTrash(now);
                var entries = await billing.ListFundEntriesOfBillAsync(billId, transactionToken);
                foreach (var entry in entries)
                {
                    entry.RestoreFromTrash(now);
                }

                auditLogger.Log(propertyId, RentalAudit.RestoreBill, RentalAudit.BillsTable, billId, null, ValuesOf(bill, roomCode, entries));
            },
            cancellationToken);

    private async Task<(Bill Bill, string RoomCode, Lease Lease)> LockAsync(long propertyId, long billId, CancellationToken transactionToken)
    {
        await access.LockForWriteAsync(propertyId, transactionToken);
        return await billing.FindBillIncludingDeletedAsync(propertyId, billId, transactionToken) ?? throw BillingErrors.BillNotFound();
    }

    private static void EnsureLeaseActive(Lease lease)
    {
        if (lease.Status != LeaseStatus.Active)
        {
            throw BillingErrors.DeletedBillOfEndedLease();
        }
    }

    private async Task EnsureStillValidAsync(Bill bill, DateTimeOffset deletedAt, CancellationToken transactionToken)
    {
        var laterBills = await billing.ListActiveBillsFromAsync([bill.LeaseId], BillingPeriod.Of(bill.Period), transactionToken);
        if (laterBills.Any(other => other.Period == bill.Period))
        {
            throw BillingErrors.BillPeriodTaken();
        }

        // Sửa hợp đồng cũng ghi lại chỉ số lúc nhận phòng. Chỉ số lúc trả phòng ở đây là của lần trả đã huỷ, không tính
        var readings = await billing.ListReadingsAsync([bill.LeaseId], transactionToken);
        if (readings.Any(reading => reading.UpdatedAt > deletedAt
            && (reading.Kind == MeterReadingKind.MoveIn || reading.Period <= bill.Period)))
        {
            throw BillingErrors.LeaseChangedSinceDeletion();
        }
    }

    private static object ValuesOf(Bill bill, string roomCode, IReadOnlyList<FundEntry> entries) => new
    {
        bill.Code,
        RoomCode = roomCode,
        Period = BillingPeriod.Of(bill.Period).ToString(),
        bill.TotalAmount,
        bill.Status,
        FundEntryCodes = string.Join(", ", entries.Select(entry => entry.Code)),
    };
}
