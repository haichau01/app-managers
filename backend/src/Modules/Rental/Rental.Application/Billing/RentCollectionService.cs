using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Cashbook;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;

namespace Rental.Application.Billing;

/// <summary>
/// Thu tiền phòng (PF05, PM10). Phiếu thu, phần trả vào từng hoá đơn và tiền vào quỹ ghi trong một transaction (mục 17.9); gửi lại
/// nhiều lần chỉ ghi một phiếu (PNT10). Huỷ phiếu thu ở <see cref="FundEntryService.CancelAsync"/>.
/// </summary>
public sealed class RentCollectionService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    IBillingRepository billing,
    ICashbookRepository cashbook,
    LeaseFundEntryRecorder leaseFundEntries,
    TimeProvider timeProvider)
{
    public Task<FundEntryReference> CollectAsync(long propertyId, long leaseId, RentReceiptInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Khoá khu cũng là khoá hoá đơn và mã chống trùng: hai lần thu chạy lần lượt, lần sau thấy nợ đã giảm
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var idempotencyKey = input.IdempotencyKey ?? "";
                IdempotencyCheck.EnsureValidKey(idempotencyKey);
                var roomCode = await billing.FindRoomCodeOfLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                var amount = input.Amount ?? 0;
                if (await cashbook.FindByIdempotencyKeyAsync(propertyId, idempotencyKey, transactionToken) is { } recorded)
                {
                    IdempotencyCheck.EnsureSameContent(
                        (FundEntryKind.RentIn, (long?)leaseId, amount, input.FundId, input.OccurredAt ?? recorded.OccurredAt),
                        (recorded.Kind, recorded.LeaseId, recorded.Amount, (long?)recorded.FundId, recorded.OccurredAt),
                        recorded.Id,
                        recorded.Code);
                    return new FundEntryReference(recorded.Id, recorded.Code);
                }

                var debts = await billing.ListDebtsAsync(leaseId, transactionToken);
                var entry = await leaseFundEntries.RecordAsync(
                    property,
                    input.FundId,
                    FundEntry.ReceiptCodeSuffix,
                    idempotencyKey,
                    input.OccurredAt,
                    timeProvider.GetUtcNow(),
                    (code, fund, origin) => FundEntry.CreateRentReceipt(code, fund, amount, leaseId, roomCode, debts, origin),
                    transactionToken);
                return new FundEntryReference(entry.Id, entry.Code);
            },
            cancellationToken);
}

/// <param name="OccurredAt">Giờ nhận tiền khi ghi lùi ngày; null là bây giờ (17.5 quy tắc 14).</param>
public sealed record RentReceiptInput(string? IdempotencyKey, long? Amount, long? FundId, DateTimeOffset? OccurredAt);
