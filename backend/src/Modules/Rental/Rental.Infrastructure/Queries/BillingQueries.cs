using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Application.Billing;
using Rental.Application.Common;
using Rental.Domain.Billing;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Queries;

internal sealed class BillingQueries(AppDbContext dbContext) : IBillingQueries
{
    public async Task<IReadOnlyList<MeterSheetRow>> ListMeterSheetRowsAsync(
        long propertyId, BillingPeriod period, DateOnly lastReadOn, CancellationToken cancellationToken)
    {
        var rows = await (
            from lease in dbContext.Set<Lease>()
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            join tenant in dbContext.Set<Tenant>() on lease.MainTenantId equals tenant.Id
            where room.PropertyId == propertyId && lease.Status == LeaseStatus.Active && lease.StartDate <= lastReadOn
            orderby room.Code.Length, room.Code
            select new
            {
                lease.Id,
                lease.RoomId,
                RoomCode = room.Code,
                MainTenantName = tenant.FullName,
                BillId = dbContext.Set<Bill>()
                    .Where(bill => bill.LeaseId == lease.Id && bill.Period == period.FirstDay && bill.Status == BillStatus.Active)
                    .Select(bill => (long?)bill.Id)
                    .SingleOrDefault(),
                // Như BillService: số của kỳ này là số cũ của kỳ sau
                IsLocked = dbContext.Set<Bill>()
                    .Any(bill => bill.LeaseId == lease.Id && bill.Period >= period.FirstDay && bill.Status == BillStatus.Active),
            })
            .ToListAsync(cancellationToken);
        var leaseIds = rows.Select(row => row.Id).ToList();
        var readings = (await dbContext.Set<MeterReading>()
            .AsNoTracking()
            .Where(reading => leaseIds.Contains(reading.LeaseId))
            .ToListAsync(cancellationToken)).ToLookup(reading => reading.LeaseId);

        return
        [
            .. rows.Select(row =>
            {
                var readingsOfLease = readings[row.Id].ToList();
                var previous = MonthlyReading.PreviousOf(period, readingsOfLease);
                var current = readingsOfLease.SingleOrDefault(reading => reading.Period == period.FirstDay);
                return new MeterSheetRow(
                    row.Id,
                    row.RoomId,
                    row.RoomCode,
                    row.MainTenantName,
                    new PreviousReadingView(previous.ReadOn, previous.ElectricityReading, previous.WaterReading),
                    current is null ? null : CurrentReadingView.Of(current),
                    row.BillId,
                    row.IsLocked);
            }),
        ];
    }

    public async Task<IReadOnlyList<BillListItem>> ListBillsAsync(long propertyId, BillingPeriod period, CancellationToken cancellationToken)
    {
        var rows = await (
            from bill in dbContext.Set<Bill>().AsNoTracking()
            join lease in dbContext.Set<Lease>() on bill.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            join tenant in dbContext.Set<Tenant>() on lease.MainTenantId equals tenant.Id
            join balance in BillBalances.Of(dbContext) on bill.Id equals balance.BillId
            where room.PropertyId == propertyId && bill.Period == period.FirstDay
            orderby room.Code.Length, room.Code, bill.Id
            select new
            {
                bill.Id,
                bill.Code,
                RoomCode = room.Code,
                MainTenantName = tenant.FullName,
                bill.TotalAmount,
                balance.PaidAmount,
                balance.DebtAmount,
                bill.Status,
                bill.CreatedAt,
            })
            .ToListAsync(cancellationToken);
        return
        [
            .. rows.Select(row => new BillListItem(
                row.Id,
                row.Code,
                row.RoomCode,
                row.MainTenantName,
                row.TotalAmount,
                row.PaidAmount,
                row.DebtAmount,
                EnumNames.Of(row.Status),
                row.CreatedAt)),
        ];
    }

    public async Task<BillDetail?> FindBillAsync(long propertyId, long billId, CancellationToken cancellationToken)
    {
        var row = await (
            from bill in dbContext.Set<Bill>().AsNoTracking()
            join lease in dbContext.Set<Lease>() on bill.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            join tenant in dbContext.Set<Tenant>() on lease.MainTenantId equals tenant.Id
            join creator in dbContext.Set<User>() on bill.CreatedById equals creator.Id
            where bill.Id == billId && room.PropertyId == propertyId
            select new
            {
                Bill = bill,
                RoomId = room.Id,
                RoomCode = room.Code,
                MainTenantName = tenant.FullName,
                IsLeaseEnded = lease.Status == LeaseStatus.Ended,
                IsFinal = dbContext.Set<MeterReading>()
                    .Any(reading => reading.Id == bill.MeterReadingId && reading.Kind == MeterReadingKind.MoveOut),
                CreatorLastName = creator.LastName,
                CreatorFirstName = creator.FirstName,
                Canceller = dbContext.Set<User>()
                    .Where(user => user.Id == bill.CancelledById)
                    .Select(user => new { user.LastName, user.FirstName })
                    .FirstOrDefault(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var lines = await dbContext.Set<BillLine>()
            .AsNoTracking()
            .Where(line => line.BillId == billId)
            .OrderBy(line => line.Id)
            .ToListAsync(cancellationToken);
        var found = row.Bill;
        var balances = await BillBalances.Of(dbContext)
            .Where(balance => balance.LeaseId == found.LeaseId)
            .ToListAsync(cancellationToken);
        var own = balances.Single(balance => balance.BillId == billId);
        return new BillDetail(
            found.Id,
            found.LeaseId,
            found.Code,
            BillingPeriod.Of(found.Period).ToString(),
            row.RoomId,
            row.RoomCode,
            row.MainTenantName,
            row.IsFinal,
            row.IsLeaseEnded,
            [.. lines.Select(BillLineView.Of)],
            found.TotalAmount,
            own.PaidAmount,
            own.DepositDeducted,
            own.DebtAmount,
            PreviousDebt: balances.Where(balance => balance.Period < found.Period).Sum(balance => balance.DebtAmount),
            LeaseDebt: balances.Sum(balance => balance.DebtAmount),
            EnumNames.Of(found.Status),
            found.CreatedAt,
            User.ComposeFullName(row.CreatorLastName, row.CreatorFirstName),
            found.CancelReason,
            row.Canceller is null ? null : User.ComposeFullName(row.Canceller.LastName, row.Canceller.FirstName),
            found.CancelledAt);
    }
}
