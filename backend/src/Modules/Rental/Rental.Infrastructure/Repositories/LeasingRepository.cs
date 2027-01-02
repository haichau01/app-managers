using AppManagers.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Repositories;

internal sealed class LeasingRepository(AppDbContext dbContext) : ILeasingRepository
{
    public Task<Tenant?> FindTenantAsync(long propertyId, long tenantId, CancellationToken cancellationToken) =>
        dbContext.Set<Tenant>().SingleOrDefaultAsync(tenant => tenant.Id == tenantId && tenant.PropertyId == propertyId, cancellationToken);

    public Task<TenantDocument?> FindDocumentAsync(long tenantId, DocumentSide side, CancellationToken cancellationToken) =>
        dbContext.Set<TenantDocument>().SingleOrDefaultAsync(document => document.TenantId == tenantId && document.Side == side, cancellationToken);

    public async Task<IReadOnlyList<TenantDocument>> ListDocumentsAsync(long tenantId, CancellationToken cancellationToken) =>
        await dbContext.Set<TenantDocument>().Where(document => document.TenantId == tenantId).ToListAsync(cancellationToken);

    public Task<bool> IsInRoomAsync(long tenantId, CancellationToken cancellationToken) =>
        dbContext.Set<Lease>().AnyAsync(
            lease => lease.Status == LeaseStatus.Active
                && (lease.MainTenantId == tenantId
                    || dbContext.Set<LeaseOccupant>().Any(occupant => occupant.LeaseId == lease.Id && occupant.TenantId == tenantId)),
            cancellationToken);

    public async Task<(Lease Lease, Room Room)?> FindActiveLeaseAsync(long propertyId, long leaseId, CancellationToken cancellationToken)
    {
        var found = await FindLeaseAsync(propertyId, leaseId, cancellationToken);
        return found is { Lease.Status: LeaseStatus.Active } ? found : null;
    }

    public async Task<(Lease Lease, Room Room)?> FindLeaseAsync(long propertyId, long leaseId, CancellationToken cancellationToken)
    {
        var row = await (
            from lease in dbContext.Set<Lease>()
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where lease.Id == leaseId && lease.Status != LeaseStatus.Cancelled && room.PropertyId == propertyId && room.DeletedAt == null
            select new { Lease = lease, Room = room })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : (row.Lease, row.Room);
    }

    public Task<bool> IsRoomOfLeaseDeletedAsync(long leaseId, CancellationToken cancellationToken) =>
        dbContext.Set<Lease>().AnyAsync(
            lease => lease.Id == leaseId && dbContext.Set<Room>().Any(room => room.Id == lease.RoomId && room.DeletedAt != null),
            cancellationToken);

    public Task<bool> HasNewerLeaseAsync(Lease lease, CancellationToken cancellationToken) =>
        dbContext.Set<Lease>().AnyAsync(
            other => other.RoomId == lease.RoomId && other.Id > lease.Id && other.Status != LeaseStatus.Cancelled, cancellationToken);

    public Task<bool> HasActiveDepositRefundAsync(long leaseId, CancellationToken cancellationToken) =>
        dbContext.Set<FundEntry>().AnyAsync(
            entry => entry.LeaseId == leaseId && entry.Kind == FundEntryKind.DepositOut && entry.Status == FundEntryStatus.Active,
            cancellationToken);

    public Task<Tenant?> FindTenantByIdempotencyKeyAsync(long propertyId, string idempotencyKey, CancellationToken cancellationToken) =>
        dbContext.Set<Tenant>().SingleOrDefaultAsync(
            tenant => tenant.IdempotencyKey == idempotencyKey && tenant.PropertyId == propertyId, cancellationToken);

    public Task<Lease?> FindLeaseByIdempotencyKeyAsync(long propertyId, string idempotencyKey, CancellationToken cancellationToken) =>
        dbContext.Set<Lease>().SingleOrDefaultAsync(
            lease => lease.IdempotencyKey == idempotencyKey
                && dbContext.Set<Room>().Any(room => room.Id == lease.RoomId && room.PropertyId == propertyId),
            cancellationToken);

    public async Task<IReadOnlyList<LeaseOccupant>> ListOccupantsAsync(long leaseId, CancellationToken cancellationToken) =>
        await dbContext.Set<LeaseOccupant>().Where(occupant => occupant.LeaseId == leaseId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaseServiceFee>> ListLeaseServiceFeesAsync(long leaseId, CancellationToken cancellationToken) =>
        await dbContext.Set<LeaseServiceFee>().Where(row => row.LeaseId == leaseId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ServiceFee>> ListServiceFeesAsync(long propertyId, CancellationToken cancellationToken) =>
        await dbContext.Set<ServiceFee>().Where(fee => fee.PropertyId == propertyId).OrderBy(fee => fee.Id).ToListAsync(cancellationToken);

    public Task<MeterReading> GetMoveInReadingAsync(long leaseId, CancellationToken cancellationToken) =>
        dbContext.Set<MeterReading>().SingleAsync(
            reading => reading.LeaseId == leaseId && reading.Kind == MeterReadingKind.MoveIn, cancellationToken);

    public Task<long> SumDepositHeldAsync(long leaseId, CancellationToken cancellationToken) =>
        DepositBalances.Of(dbContext).Where(balance => balance.LeaseId == leaseId).Select(balance => balance.Held).SingleAsync(cancellationToken);

    public void Add(Tenant tenant) => dbContext.Add(tenant);

    public void Add(TenantDocument document) => dbContext.Add(document);

    public void Add(Lease lease) => dbContext.Add(lease);

    public void Add(LeaseOccupant occupant) => dbContext.Add(occupant);

    public void Add(LeaseServiceFee serviceFee) => dbContext.Add(serviceFee);

    public void Add(MeterReading reading) => dbContext.Add(reading);

    public void Remove(TenantDocument document) => dbContext.Remove(document);

    public void Remove(LeaseOccupant occupant) => dbContext.Remove(occupant);

    public void Remove(LeaseServiceFee serviceFee) => dbContext.Remove(serviceFee);
}
