using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Cashbook;
using Rental.Application.Records;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Common;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Application.Leasing;

/// <summary>
/// Cho thuê phòng trống, sửa, xoá hợp đồng, nhận cọc (PF09, PF10, PM07, mục 17.3). Hợp đồng, chỉ số lúc vào, phiếu thu cọc và trạng
/// thái phòng ghi trong một transaction; gửi lại nhiều lần chỉ ghi một hợp đồng.
/// </summary>
public sealed class LeaseService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    IPropertyRepository properties,
    ILeasingRepository leasing,
    ICashbookRepository cashbook,
    IBillingRepository billing,
    LeaseFundEntryRecorder leaseFundEntries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    /// <returns>Id của hợp đồng.</returns>
    public Task<long> CreateAsync(long propertyId, long roomId, NewLeaseInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Khoá khu cũng là khoá mã chống trùng: hai lần gửi chạy lần lượt, lần sau thấy hợp đồng đã ghi
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var idempotencyKey = input.IdempotencyKey ?? "";
                IdempotencyCheck.EnsureValidKey(idempotencyKey);
                var room = await properties.FindRoomAsync(propertyId, roomId, transactionToken) ?? throw RentalErrors.RoomNotFound();
                var terms = input.ToTerms();
                var depositReceived = input.DepositReceived ?? terms.DepositAmount;
                if (await leasing.FindLeaseByIdempotencyKeyAsync(propertyId, idempotencyKey, transactionToken) is { } recorded)
                {
                    var moveIn = await leasing.GetMoveInReadingAsync(recorded.Id, transactionToken);
                    var fees = await leasing.ListLeaseServiceFeesAsync(recorded.Id, transactionToken);
                    var deposit = await cashbook.FindByIdempotencyKeyAsync(propertyId, idempotencyKey, transactionToken);
                    var recordedTenant = await FindTenantAsync(propertyId, recorded.MainTenantId, transactionToken);
                    var isSameNewTenant = input.MainTenantId is null && NameRules.Normalize(input.MainTenantName) == recordedTenant?.FullName;
                    IdempotencyCheck.EnsureSameContent(
                        (
                            roomId,
                            isSameNewTenant ? recorded.MainTenantId : input.MainTenantId,
                            terms,
                            JoinIds(input.ServiceFeeIds ?? []),
                            input.ElectricityReading,
                            moveIn.WaterReading is null ? null : input.WaterReading,
                            depositReceived,
                            depositReceived == 0 ? null : input.DepositFundId,
                            depositReceived == 0 ? null : input.DepositOccurredAt ?? deposit?.OccurredAt),
                        (
                            recorded.RoomId,
                            (long?)recorded.MainTenantId,
                            TermsOf(recorded),
                            JoinIds(fees.Select(fee => fee.ServiceFeeId)),
                            (decimal?)moveIn.ElectricityReading,
                            moveIn.WaterReading,
                            deposit?.Amount ?? 0,
                            deposit?.FundId,
                            deposit?.OccurredAt),
                        recorded.Id,
                        $"hợp đồng phòng {room.Code}");
                    return recorded.Id;
                }

                var now = timeProvider.GetUtcNow();
                var tenant = input is { MainTenantId: null, MainTenantName: { } newTenantName }
                    ? await AddTenantAsync(propertyId, room, newTenantName, idempotencyKey, now, transactionToken)
                    : await FindTenantAsync(propertyId, input.MainTenantId, transactionToken) ?? throw LeasingErrors.TenantNotFound();
                var lease = Lease.Create(room, tenant.Id, terms, idempotencyKey, now);
                leasing.Add(lease);

                // Lưu để có id cho các dòng của hợp đồng
                await unitOfWork.SaveChangesAsync(transactionToken);
                var reading = MeterReading.CreateMoveIn(lease, property.WaterPricing, input.ElectricityReading, input.WaterReading, now);
                leasing.Add(reading);
                var feeNames = await SetServiceFeesAsync(propertyId, lease.Id, input.ServiceFeeIds ?? [], now, transactionToken);
                var values = LeaseValues.Of(lease, room, tenant, reading, feeNames);
                auditLogger.Log(propertyId, RentalAudit.CreateLease, RentalAudit.LeasesTable, lease.Id, null, values);
                if (depositReceived != 0)
                {
                    lease.EnsureCanReceiveDeposit(depositReceived, depositHeld: 0);
                    await AddDepositAsync(
                        property, room, lease, depositReceived, input.DepositFundId, idempotencyKey, input.DepositOccurredAt, now, transactionToken);
                }

                return lease.Id;
            },
            cancellationToken);

    public Task UpdateAsync(long propertyId, long leaseId, LeaseInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var (lease, room) = await leasing.FindActiveLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                var tenant = await FindTenantAsync(propertyId, lease.MainTenantId, transactionToken) ?? throw LeasingErrors.TenantNotFound();
                var reading = await leasing.GetMoveInReadingAsync(leaseId, transactionToken);
                var before = LeaseValues.Of(lease, room, tenant, reading, await ListFeeNamesAsync(propertyId, leaseId, transactionToken));
                var depositHeld = await leasing.SumDepositHeldAsync(leaseId, transactionToken);
                var coOccupants = await leasing.ListOccupantsAsync(leaseId, transactionToken);
                var now = timeProvider.GetUtcNow();

                var terms = input.ToTerms();
                if (await billing.HasActiveBillAsync(leaseId, transactionToken))
                {
                    EnsureBilledPartUnchanged(lease, reading, terms, input);
                    lease.Update(terms, depositHeld, coOccupants.Count, now);
                }
                else
                {
                    lease.Update(terms, depositHeld, coOccupants.Count, now);
                    reading.CorrectMoveIn(lease, property.WaterPricing, input.ElectricityReading, input.WaterReading, now);
                }

                var feeNames = await SetServiceFeesAsync(propertyId, leaseId, input.ServiceFeeIds ?? [], now, transactionToken);

                var after = LeaseValues.Of(lease, room, tenant, reading, feeNames);
                if (before != after)
                {
                    auditLogger.Log(propertyId, RentalAudit.UpdateLease, RentalAudit.LeasesTable, leaseId, before, after);
                }
            },
            cancellationToken);

    /// <summary>Nhận nốt tiền cọc còn thiếu, ví dụ sau khi huỷ phiếu nhận cọc ghi nhầm (PF10).</summary>
    public Task<FundEntryReference> ReceiveDepositAsync(long propertyId, long leaseId, DepositInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var idempotencyKey = input.IdempotencyKey ?? "";
                IdempotencyCheck.EnsureValidKey(idempotencyKey);
                var (lease, room) = await leasing.FindActiveLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                var amount = input.Amount ?? 0;
                if (await cashbook.FindByIdempotencyKeyAsync(propertyId, idempotencyKey, transactionToken) is { } recorded)
                {
                    IdempotencyCheck.EnsureSameContent(
                        ((long?)leaseId, amount, input.FundId, input.OccurredAt ?? recorded.OccurredAt),
                        (recorded.LeaseId, recorded.Amount, (long?)recorded.FundId, recorded.OccurredAt),
                        recorded.Id,
                        recorded.Code);
                    return new FundEntryReference(recorded.Id, recorded.Code);
                }

                lease.EnsureCanReceiveDeposit(amount, await leasing.SumDepositHeldAsync(leaseId, transactionToken));
                var now = timeProvider.GetUtcNow();
                var entry = await AddDepositAsync(property, room, lease, amount, input.FundId, idempotencyKey, input.OccurredAt, now, transactionToken);
                return new FundEntryReference(entry.Id, entry.Code);
            },
            cancellationToken);

    /// <summary>
    /// Xoá hợp đồng tạo nhầm (17.5 quy tắc 23a): huỷ phiếu nhận cọc cùng lúc, phòng về Trống. Hợp đồng, chỉ số lúc vào và phiếu vẫn giữ để tra cứu.
    /// </summary>
    public Task CancelAsync(long propertyId, long leaseId, string? reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var (lease, room) = await leasing.FindActiveLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                if (await billing.HasActiveBillAsync(leaseId, transactionToken))
                {
                    throw LeasingErrors.LeaseHasBills();
                }

                var cancelReason = NameRules.RequireName(reason ?? "", Lease.MaxCancelReasonLength, "Lý do xoá");
                var tenant = await FindTenantAsync(propertyId, lease.MainTenantId, transactionToken) ?? throw LeasingErrors.TenantNotFound();
                var deposits = await cashbook.ListActiveEntriesOfLeaseAsync(leaseId, FundEntryKind.DepositIn, transactionToken);
                var now = timeProvider.GetUtcNow();
                foreach (var deposit in deposits)
                {
                    leaseFundEntries.Cancel(property, deposit, cancelReason, now);
                }

                lease.Cancel(room, now);
                var values = new
                {
                    RoomCode = room.Code,
                    TenantName = tenant.FullName,
                    lease.Status,
                    DepositCancelled = deposits.Sum(deposit => deposit.Amount),
                    CancelReason = cancelReason,
                };
                auditLogger.Log(propertyId, RentalAudit.CancelLease, RentalAudit.LeasesTable, leaseId, new { Status = LeaseStatus.Active }, values);
            },
            cancellationToken);

    // Hoá đơn đầu tiên tính tiền phòng từ ngày vào và điện nước từ chỉ số lúc vào
    private static void EnsureBilledPartUnchanged(Lease lease, MeterReading moveIn, LeaseTerms terms, LeaseInput input)
    {
        if (terms.StartDate != lease.StartDate
            || input.ElectricityReading != moveIn.ElectricityReading
            || input.WaterReading != moveIn.WaterReading)
        {
            throw BillingErrors.LeaseAlreadyBilled();
        }
    }

    private Task<FundEntry> AddDepositAsync(
        Property property,
        Room room,
        Lease lease,
        long amount,
        long? fundId,
        string idempotencyKey,
        DateTimeOffset? occurredAt,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        leaseFundEntries.RecordAsync(
            property,
            fundId,
            FundEntry.ReceiptCodeSuffix,
            idempotencyKey,
            occurredAt,
            now,
            (code, fund, origin) => FundEntry.CreateDeposit(code, fund, amount, lease.Id, room.Code, origin),
            cancellationToken);

    /// <summary>Đặt lại các phí của hợp đồng. Phí đã ngừng dùng chỉ giữ lại được nếu hợp đồng đang có.</summary>
    /// <returns>Tên các phí, để ghi nhật ký.</returns>
    private async Task<string> SetServiceFeesAsync(
        long propertyId, long leaseId, IReadOnlyList<long> serviceFeeIds, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var current = await leasing.ListLeaseServiceFeesAsync(leaseId, cancellationToken);
        var currentIds = current.Select(row => row.ServiceFeeId).ToHashSet();
        var chosen = (await leasing.ListServiceFeesAsync(propertyId, cancellationToken))
            .Where(fee => serviceFeeIds.Contains(fee.Id) && (fee.IsActive || currentIds.Contains(fee.Id)))
            .ToList();
        if (chosen.Count != serviceFeeIds.Distinct().Count())
        {
            throw RentalErrors.ServiceFeeNotFound();
        }

        foreach (var removed in current.Where(row => !serviceFeeIds.Contains(row.ServiceFeeId)))
        {
            leasing.Remove(removed);
        }

        foreach (var added in chosen.Where(fee => !currentIds.Contains(fee.Id)))
        {
            leasing.Add(LeaseServiceFee.Create(leaseId, added.Id, now));
        }

        return JoinNames(chosen);
    }

    private async Task<string> ListFeeNamesAsync(long propertyId, long leaseId, CancellationToken cancellationToken)
    {
        var feeIds = (await leasing.ListLeaseServiceFeesAsync(leaseId, cancellationToken)).Select(row => row.ServiceFeeId).ToHashSet();
        return JoinNames((await leasing.ListServiceFeesAsync(propertyId, cancellationToken)).Where(fee => feeIds.Contains(fee.Id)));
    }

    private static string JoinNames(IEnumerable<ServiceFee> fees) => string.Join(", ", fees.Select(fee => fee.Name));

    private static string JoinIds(IEnumerable<long> ids) => string.Join(",", ids.Distinct().Order());

    private async Task<Tenant?> FindTenantAsync(long propertyId, long? tenantId, CancellationToken cancellationToken) =>
        tenantId is { } id ? await leasing.FindTenantAsync(propertyId, id, cancellationToken) : null;

    // Chỉ có tên: điện thoại, CCCD bổ sung sau ở trang khách. Dùng lại mã chống trùng của hợp đồng vì khách và hợp đồng ghi cùng lúc
    private async Task<Tenant> AddTenantAsync(
        long propertyId, Room room, string fullName, string idempotencyKey, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var tenant = Tenant.Create(propertyId, fullName, phone: null, birthDate: null, idNumber: null, idempotencyKey, now);
        leasing.Add(tenant);

        // Lưu để có id nối vào hợp đồng và ghi nhật ký
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var values = new { tenant.FullName, tenant.Phone, tenant.BirthDate, RoomCode = room.Code };
        auditLogger.Log(propertyId, RentalAudit.CreateTenant, RentalAudit.TenantsTable, tenant.Id, null, values);
        return tenant;
    }

    private static LeaseTerms TermsOf(Lease lease) =>
        LeaseTerms.Create(lease.StartDate, lease.EndDate, lease.Rent, lease.DepositAmount, lease.OccupantCount, lease.VehicleCount);

    private sealed record LeaseValues(
        string RoomCode,
        string TenantName,
        DateOnly StartDate,
        DateOnly? EndDate,
        long Rent,
        long DepositAmount,
        int OccupantCount,
        int VehicleCount,
        string ServiceFees,
        decimal ElectricityReading,
        decimal? WaterReading)
    {
        public static LeaseValues Of(Lease lease, Room room, Tenant tenant, MeterReading reading, string feeNames) => new(
            room.Code,
            tenant.FullName,
            lease.StartDate,
            lease.EndDate,
            lease.Rent,
            lease.DepositAmount,
            lease.OccupantCount,
            lease.VehicleCount,
            feeNames,
            reading.ElectricityReading,
            reading.WaterReading);
    }
}
