using AppManagers.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Application.Billing;
using Rental.Application.Leasing;
using Rental.Domain.Billing;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Queries;

internal sealed class LeasingQueries(AppDbContext dbContext) : ILeasingQueries
{
    private const int MaxBillsOfLease = 12;
    private const int MaxPastLeases = 10;

    private IQueryable<Tenant> Tenants => dbContext.Set<Tenant>().AsNoTracking();

    public async Task<IReadOnlyList<TenantSummary>> ListTenantsAsync(long propertyId, CancellationToken cancellationToken) =>
        await SummariesOf(Tenants.Where(tenant => tenant.PropertyId == propertyId).OrderBy(tenant => tenant.FullName).ThenBy(tenant => tenant.Id))
            .ToListAsync(cancellationToken);

    public Task<TenantDetail?> FindTenantAsync(long propertyId, long tenantId, CancellationToken cancellationToken) =>
        Tenants
            .Where(tenant => tenant.Id == tenantId && tenant.PropertyId == propertyId)
            .Select(tenant => new TenantDetail(
                tenant.Id,
                tenant.FullName,
                tenant.Phone,
                tenant.BirthDate,
                tenant.IdNumber,
                dbContext.Set<TenantDocument>()
                    .Where(document => document.TenantId == tenant.Id && document.Side == DocumentSide.Front)
                    .Select(document => (DateTimeOffset?)document.UpdatedAt)
                    .SingleOrDefault(),
                dbContext.Set<TenantDocument>()
                    .Where(document => document.TenantId == tenant.Id && document.Side == DocumentSide.Back)
                    .Select(document => (DateTimeOffset?)document.UpdatedAt)
                    .SingleOrDefault()))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<TenantDocumentFile?> FindDocumentAsync(
        long propertyId, long tenantId, DocumentSide side, CancellationToken cancellationToken) =>
        dbContext.Set<TenantDocument>()
            .Where(document => document.TenantId == tenantId
                && document.Side == side
                && dbContext.Set<Tenant>().Any(tenant => tenant.Id == tenantId && tenant.PropertyId == propertyId))
            .Select(document => new TenantDocumentFile(document.Content, document.ContentType))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<LeaseView?> FindCurrentLeaseAsync(long roomId, CancellationToken cancellationToken)
    {
        var lease = await dbContext.Set<Lease>()
            .AsNoTracking()
            .SingleOrDefaultAsync(lease => lease.RoomId == roomId && lease.Status == LeaseStatus.Active, cancellationToken);
        if (lease is null)
        {
            return null;
        }

        var mainTenant = await SummariesOf(Tenants.Where(tenant => tenant.Id == lease.MainTenantId)).SingleAsync(cancellationToken);
        var coOccupants = await SummariesOf(
            from occupant in dbContext.Set<LeaseOccupant>()
            join tenant in dbContext.Set<Tenant>() on occupant.TenantId equals tenant.Id
            where occupant.LeaseId == lease.Id
            orderby occupant.Id
            select tenant)
            .ToListAsync(cancellationToken);
        var serviceFees = await (
            from row in dbContext.Set<LeaseServiceFee>()
            join fee in dbContext.Set<ServiceFee>() on row.ServiceFeeId equals fee.Id
            where row.LeaseId == lease.Id
            orderby fee.Id
            select new LeaseServiceFeeView(fee.Id, fee.Name))
            .ToListAsync(cancellationToken);
        var readings = await dbContext.Set<MeterReading>()
            .AsNoTracking()
            .Where(reading => reading.LeaseId == lease.Id)
            .ToListAsync(cancellationToken);
        var bills = await dbContext.Set<Bill>()
            .AsNoTracking()
            .Where(bill => bill.LeaseId == lease.Id && bill.Status == BillStatus.Active)
            .OrderByDescending(bill => bill.Period)
            .Take(MaxBillsOfLease)
            .ToListAsync(cancellationToken);
        var debts = await BillBalances.Of(dbContext)
            .Where(balance => balance.LeaseId == lease.Id && balance.DebtAmount > 0)
            .ToDictionaryAsync(balance => balance.BillId, balance => balance.DebtAmount, cancellationToken);
        var depositHeld = await DepositBalances.Of(dbContext)
            .Where(balance => balance.LeaseId == lease.Id)
            .Select(balance => balance.Held)
            .SingleAsync(cancellationToken);

        return new LeaseView(
            lease.Id,
            mainTenant,
            coOccupants,
            lease.StartDate,
            lease.EndDate,
            lease.Rent,
            lease.DepositAmount,
            depositHeld,
            lease.OccupantCount,
            lease.VehicleCount,
            serviceFees,
            MoveInReadingOf(readings),
            LatestReadingOf(readings),
            debts.Values.Sum(),
            [
                .. bills.Select(bill => new LeaseBillView(
                    bill.Id, bill.Code, BillingPeriod.Of(bill.Period).ToString(), bill.TotalAmount, debts.GetValueOrDefault(bill.Id))),
            ]);
    }

    public async Task<IReadOnlyList<PastLeaseView>> ListPastLeasesAsync(long roomId, CancellationToken cancellationToken) =>
        await (
            from lease in dbContext.Set<Lease>()
            join tenant in dbContext.Set<Tenant>() on lease.MainTenantId equals tenant.Id
            join deposit in DepositBalances.Of(dbContext) on lease.Id equals deposit.LeaseId
            join bill in dbContext.Set<Bill>() on lease.Id equals bill.LeaseId
            join reading in dbContext.Set<MeterReading>() on bill.MeterReadingId equals reading.Id
            where lease.RoomId == roomId
                && lease.Status == LeaseStatus.Ended
                && bill.Status == BillStatus.Active
                && reading.Kind == MeterReadingKind.MoveOut
            orderby lease.Id descending
            select new PastLeaseView(
                lease.Id,
                tenant.FullName,
                lease.StartDate,
                lease.MoveOutDate!.Value,
                bill.Id,
                BillBalances.Of(dbContext).Where(balance => balance.LeaseId == lease.Id).Sum(balance => balance.DebtAmount),
                deposit.Held))
            .Take(MaxPastLeases)
            .ToListAsync(cancellationToken);

    private static PreviousReadingView MoveInReadingOf(List<MeterReading> readings)
    {
        var moveIn = readings.Single(reading => reading.Kind == MeterReadingKind.MoveIn);
        return new PreviousReadingView(moveIn.ReadOn, moveIn.ElectricityReading, moveIn.WaterReading);
    }

    private static MeterReadingView LatestReadingOf(List<MeterReading> readings)
    {
        var latest = MonthlyReading.PreviousOf(BillingPeriod.Of(DateOnly.MaxValue), readings);
        var previous = latest.Period is { } period ? MonthlyReading.PreviousOf(BillingPeriod.Of(period), readings) : null;
        return new MeterReadingView(
            latest.ReadOn,
            latest.ElectricityReading,
            latest.WaterReading,
            previous is null ? null : MeterUsage.OfElectricity(previous, latest)?.Quantity,
            previous is null ? null : MeterUsage.OfWater(previous, latest)?.Quantity);
    }

    private IQueryable<TenantSummary> SummariesOf(IQueryable<Tenant> tenants) =>
        tenants.Select(tenant => new TenantSummary(
            tenant.Id,
            tenant.FullName,
            tenant.Phone,
            tenant.IdNumber != null,
            dbContext.Set<TenantDocument>().Any(document => document.TenantId == tenant.Id && document.Side == DocumentSide.Front),
            dbContext.Set<TenantDocument>().Any(document => document.TenantId == tenant.Id && document.Side == DocumentSide.Back),
            (
                from lease in dbContext.Set<Lease>()
                join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
                where lease.Status == LeaseStatus.Active
                    && (lease.MainTenantId == tenant.Id
                        || dbContext.Set<LeaseOccupant>().Any(occupant => occupant.LeaseId == lease.Id && occupant.TenantId == tenant.Id))
                orderby lease.Id
                select room.Code).FirstOrDefault()));
}
