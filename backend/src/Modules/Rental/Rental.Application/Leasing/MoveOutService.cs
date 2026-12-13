using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Billing;
using Rental.Application.Cashbook;
using Rental.Application.Records;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Application.Leasing;

/// <summary>
/// Trả phòng và huỷ trả phòng (PF10, PF11, PM11, 17.5 quy tắc 17–23). Số cuối, hoá đơn cuối, trừ cọc, phiếu chi trả cọc và trạng thái
/// phòng ghi trong một transaction; gửi lại nhiều lần chỉ trả phòng một lần.
/// </summary>
public sealed class MoveOutService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    ILeasingRepository leasing,
    IBillingRepository billing,
    ICashbookRepository cashbook,
    LeaseFundEntryRecorder leaseFundEntries,
    ICodeGenerator codeGenerator,
    ICurrentUser currentUser,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    /// <summary>Tính đúng như lúc trả phòng nhưng không ghi gì, để app hiện số tiền trước khi bấm.</summary>
    public Task<MoveOutPreview> PreviewAsync(long propertyId, long leaseId, MoveOutInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var (lease, room) = await leasing.FindLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                EnsureNotEnded(lease);
                var draft = await DraftAsync(property, lease, room, input, timeProvider.GetUtcNow(), transactionToken);
                return new MoveOutPreview(
                    [.. draft.Bill.Lines.Select(BillLineView.Of)],
                    draft.Bill.TotalAmount,
                    draft.PreviousDebt,
                    draft.DepositHeld,
                    draft.Settlement.Deducted,
                    draft.Settlement.Refund,
                    draft.Settlement.RemainingDebt);
            },
            cancellationToken);

    /// <returns>Hoá đơn cuối.</returns>
    public Task<BillReference> MoveOutAsync(long propertyId, long leaseId, NewMoveOutInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Khoá khu cũng là khoá mã chống trùng: hai lần gửi chạy lần lượt, lần sau thấy hợp đồng đã kết thúc
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var idempotencyKey = input.IdempotencyKey ?? "";
                IdempotencyCheck.EnsureValidKey(idempotencyKey);
                var (lease, room) = await leasing.FindLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                if (lease.MoveOutKey == idempotencyKey)
                {
                    return await FindRecordedAsync(property, lease, input, transactionToken);
                }

                EnsureNotEnded(lease);
                var now = timeProvider.GetUtcNow();
                var draft = await DraftAsync(property, lease, room, input, now, transactionToken);
                if (input.RefundAmount != draft.Settlement.Refund || input.RemainingDebt != draft.Settlement.RemainingDebt)
                {
                    throw LeasingErrors.MoveOutAmountChanged();
                }

                var bill = await AddFinalBillAsync(property, lease, draft, now, transactionToken);
                if (draft.Settlement.Deducted > 0)
                {
                    var debts = await billing.ListDebtsAsync(leaseId, transactionToken);
                    billing.Add(DepositDeduction.Create(leaseId, draft.Settlement.Deducted, debts, now));
                }

                if (draft.Settlement.Refund > 0)
                {
                    await leaseFundEntries.RecordAsync(
                        property,
                        input.RefundFundId,
                        FundEntry.PaymentCodeSuffix,
                        idempotencyKey,
                        occurredAt: null,
                        now,
                        (code, fund, origin) => FundEntry.CreateDepositRefund(code, fund, draft.Settlement.Refund, leaseId, room.Code, origin),
                        transactionToken);
                }

                lease.End(room, draft.Reading.Current.ReadOn, idempotencyKey, now);
                var values = new
                {
                    RoomCode = room.Code,
                    lease.MoveOutDate,
                    FinalElectricityReading = draft.Reading.Current.ElectricityReading,
                    FinalWaterReading = draft.Reading.Current.WaterReading,
                    BillCode = bill.Code,
                    bill.TotalAmount,
                    DepositDeducted = draft.Settlement.Deducted,
                    RefundAmount = draft.Settlement.Refund,
                    draft.Settlement.RemainingDebt,
                };
                auditLogger.Log(propertyId, RentalAudit.MoveOut, RentalAudit.LeasesTable, leaseId, null, values);
                return new BillReference(bill.Id, bill.Code);
            },
            cancellationToken);

    /// <summary>Huỷ trừ cọc, hoá đơn cuối và lần chốt số cuối cùng lúc; hợp đồng, phòng về như trước khi trả (17.5 quy tắc 20–22).</summary>
    public Task CancelAsync(long propertyId, long leaseId, string? reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var (lease, room) = await leasing.FindLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                var (bill, _) = await billing.FindFinalBillAsync(leaseId, transactionToken) ?? throw LeasingErrors.MoveOutAlreadyCancelled();
                if (await leasing.HasNewerLeaseAsync(lease, transactionToken))
                {
                    throw LeasingErrors.RoomHasNewerLease();
                }

                if (await leasing.HasActiveDepositRefundAsync(leaseId, transactionToken))
                {
                    throw LeasingErrors.DepositRefundActive();
                }

                var now = timeProvider.GetUtcNow();
                (await billing.FindActiveDepositDeductionAsync(leaseId, transactionToken))?.Cancel(now);

                // Lưu để số đã thu của hoá đơn cuối không còn phần trừ cọc; khách trả thêm bằng phiếu thu thì phải huỷ phiếu trước
                await unitOfWork.SaveChangesAsync(transactionToken);
                bill.Cancel(CurrentUserId(), reason, await billing.SumPaidAsync(bill.Id, transactionToken), now);
                var before = new { RoomCode = room.Code, lease.Status, lease.MoveOutDate, BillCode = bill.Code };
                lease.Reopen(room, now);
                var after = new { RoomCode = room.Code, lease.Status, lease.MoveOutDate, bill.CancelReason };
                auditLogger.Log(propertyId, RentalAudit.CancelMoveOut, RentalAudit.LeasesTable, leaseId, before, after);
            },
            cancellationToken);

    private static void EnsureNotEnded(Lease lease)
    {
        if (lease.Status == LeaseStatus.Ended)
        {
            throw LeasingErrors.LeaseAlreadyEnded();
        }
    }

    private async Task<BillReference> FindRecordedAsync(Property property, Lease lease, NewMoveOutInput input, CancellationToken cancellationToken)
    {
        var (bill, reading) = await billing.FindFinalBillAsync(lease.Id, cancellationToken) ?? throw LeasingErrors.MoveOutAlreadyCancelled();

        // Trả phòng không trả lại đồng nào thì không có phiếu chi
        var refund = await cashbook.FindByIdempotencyKeyAsync(property.Id, lease.MoveOutKey!, cancellationToken);
        await billing.LoadLinesAsync(bill, cancellationToken);
        IdempotencyCheck.EnsureSameContent(
            (
                input.MoveOutDate,
                reading.HasSameNumbers(property.WaterPricing, ElectricityOf(input), WaterOf(input)),
                input.RefundAmount,
                input.RefundAmount > 0 ? input.RefundFundId : null,
                JoinAdjustments((input.Adjustments ?? []).Select(row => row.ToAdjustment()).Select(row => (row.Kind, row.Description, row.Amount)))),
            (lease.MoveOutDate, true, (long?)(refund?.Amount ?? 0), refund?.FundId, JoinAdjustments(bill.Adjustments.Select(line => (line.Kind, line.Description, line.LineAmount)))),
            bill.Id,
            bill.Code);
        return new BillReference(bill.Id, bill.Code);
    }

    private static string JoinAdjustments(IEnumerable<(BillLineKind Kind, string Description, long Amount)> adjustments) =>
        string.Join("\n", adjustments.Order());

    private async Task<MoveOutDraft> DraftAsync(
        Property property, Lease lease, Room room, MoveOutInput input, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var moveOutDate = input.MoveOutDate ?? throw LeasingErrors.InvalidMoveOutDate();
        lease.EnsureCanMoveOutOn(moveOutDate, VietnamClock.DateOf(now));
        var period = BillingPeriod.Of(moveOutDate);
        if (await billing.FindLatestBilledMonthAsync(lease.Id, cancellationToken) is { } billedMonth && billedMonth >= period.FirstDay)
        {
            throw BillingErrors.MoveOutMonthBilled(billedMonth);
        }

        var previous = MonthlyReading.PreviousOf(period, await billing.ListReadingsAsync([lease.Id], cancellationToken));
        var current = MeterReading.CreateMoveOut(lease, moveOutDate, property.WaterPricing, ElectricityOf(input), WaterOf(input), now);
        var reading = new MonthlyReading(period, room.Code, previous, current);
        List<ServiceFee> fees = [.. (await billing.ListActiveServiceFeesAsync([lease.Id], cancellationToken))[lease.Id]];
        List<BillAdjustment> adjustments = [.. (input.Adjustments ?? []).Select(adjustment => adjustment.ToAdjustment())];
        var bill = Bill.CreateFinal(code: "", property, lease, reading, fees, adjustments, CurrentUserId(), now);

        var previousDebt = (await billing.ListDebtsAsync(lease.Id, cancellationToken)).Sum(debt => debt.Amount);
        var depositHeld = await leasing.SumDepositHeldAsync(lease.Id, cancellationToken);
        return new MoveOutDraft(
            reading, fees, adjustments, bill, previousDebt, depositHeld, MoveOutSettlement.Of(depositHeld, previousDebt + bill.TotalAmount));
    }

    private async Task<Bill> AddFinalBillAsync(
        Property property, Lease lease, MoveOutDraft draft, DateTimeOffset now, CancellationToken cancellationToken)
    {
        string[] prefixes = [FundEntry.CodePrefixOf(property.Code, Bill.CodeSuffix)];
        await codeGenerator.RegisterAsync(prefixes, cancellationToken);
        var code = (await codeGenerator.IssueAsync(prefixes, cancellationToken))[0];

        // Lưu từng bước: hoá đơn cần id của lần chốt, phần trừ cọc cần id của hoá đơn
        billing.Add(draft.Reading.Current);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var bill = Bill.CreateFinal(code, property, lease, draft.Reading, draft.Fees, draft.Adjustments, CurrentUserId(), now);
        billing.Add(bill);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return bill;
    }

    private static MeterInput ElectricityOf(MoveOutInput input) => (input.Electricity ?? throw LeasingErrors.InvalidMeterReading()).ToInput();

    private static MeterInput WaterOf(MoveOutInput input) => input.Water?.ToInput() ?? new MeterInput(null, null, null);

    private long CurrentUserId() => currentUser.UserId ?? throw new InvalidOperationException("Trả phòng chỉ ghi từ app khi đã đăng nhập.");

    /// <param name="Bill">Hoá đơn cuối tính thử: chưa có mã, chưa lưu.</param>
    private sealed record MoveOutDraft(
        MonthlyReading Reading,
        IReadOnlyList<ServiceFee> Fees,
        IReadOnlyList<BillAdjustment> Adjustments,
        Bill Bill,
        long PreviousDebt,
        long DepositHeld,
        MoveOutSettlement Settlement);
}
