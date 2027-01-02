using AppManagers.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Repositories;

internal sealed class BillingRepository(AppDbContext dbContext) : IBillingRepository
{
    public async Task<IReadOnlyList<(Lease Lease, string RoomCode)>> ListActiveLeasesAsync(
        long propertyId, IReadOnlyCollection<long> leaseIds, CancellationToken cancellationToken)
    {
        var rows = await (
            from lease in dbContext.Set<Lease>()
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where leaseIds.Contains(lease.Id) && lease.Status == LeaseStatus.Active && room.PropertyId == propertyId
            orderby room.Code.Length, room.Code
            select new { Lease = lease, room.Code })
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => (row.Lease, row.Code))];
    }

    public async Task<IReadOnlyList<MeterReading>> ListReadingsAsync(IReadOnlyCollection<long> leaseIds, CancellationToken cancellationToken) =>
        await dbContext.Set<MeterReading>().Where(reading => leaseIds.Contains(reading.LeaseId)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Bill>> ListActiveBillsFromAsync(
        IReadOnlyCollection<long> leaseIds, BillingPeriod period, CancellationToken cancellationToken) =>
        await dbContext.Set<Bill>()
            .Where(bill => leaseIds.Contains(bill.LeaseId) && bill.Period >= period.FirstDay && bill.Status == BillStatus.Active)
            .ToListAsync(cancellationToken);

    public async Task<ILookup<long, ServiceFee>> ListActiveServiceFeesAsync(
        IReadOnlyCollection<long> leaseIds, CancellationToken cancellationToken)
    {
        var rows = await (
            from row in dbContext.Set<LeaseServiceFee>()
            join fee in dbContext.Set<ServiceFee>() on row.ServiceFeeId equals fee.Id
            where leaseIds.Contains(row.LeaseId) && fee.IsActive
            orderby fee.Id
            select new { row.LeaseId, Fee = fee })
            .ToListAsync(cancellationToken);
        return rows.ToLookup(row => row.LeaseId, row => row.Fee);
    }

    public async Task<(Bill Bill, string RoomCode)?> FindBillAsync(long propertyId, long billId, CancellationToken cancellationToken)
    {
        var row = await (
            from bill in dbContext.Set<Bill>()
            join lease in dbContext.Set<Lease>() on bill.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where bill.Id == billId && room.PropertyId == propertyId
            select new { Bill = bill, room.Code })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        await LoadLinesAsync(row.Bill, cancellationToken);
        return (row.Bill, row.Code);
    }

    public async Task<(Bill Bill, string RoomCode, Lease Lease)?> FindBillIncludingDeletedAsync(
        long propertyId, long billId, CancellationToken cancellationToken)
    {
        var row = await (
            from bill in dbContext.Set<Bill>().IgnoreQueryFilters()
            join lease in dbContext.Set<Lease>() on bill.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where bill.Id == billId && room.PropertyId == propertyId
            select new { Bill = bill, room.Code, Lease = lease })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : (row.Bill, row.Code, row.Lease);
    }

    public async Task<IReadOnlyList<FundEntry>> ListFundEntriesOfBillAsync(long billId, CancellationToken cancellationToken) =>
        await dbContext.Set<FundEntry>()
            .IgnoreQueryFilters()
            .Include(entry => entry.BillAllocations)
            .Where(entry => entry.Status == FundEntryStatus.Active && entry.BillAllocations.Any(allocation => allocation.BillId == billId))
            .OrderBy(entry => entry.Id)
            .ToListAsync(cancellationToken);

    public async Task<(Bill Bill, MeterReading Reading)?> FindFinalBillAsync(long leaseId, CancellationToken cancellationToken)
    {
        var row = await (
            from bill in dbContext.Set<Bill>()
            join reading in dbContext.Set<MeterReading>() on bill.MeterReadingId equals reading.Id
            where bill.LeaseId == leaseId && bill.Status == BillStatus.Active && reading.Kind == MeterReadingKind.MoveOut
            select new { Bill = bill, Reading = reading })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : (row.Bill, row.Reading);
    }

    public Task LoadLinesAsync(Bill bill, CancellationToken cancellationToken) =>
        dbContext.Entry(bill).Collection(loaded => loaded.Lines).LoadAsync(cancellationToken);

    public Task<Bill?> FindReplacedBillAsync(Bill finalBill, CancellationToken cancellationToken) =>
        dbContext.Set<Bill>().SingleOrDefaultAsync(bill => bill.Id == finalBill.ReplacedBillId, cancellationToken);

    public Task<DepositDeduction?> FindActiveDepositDeductionAsync(long leaseId, CancellationToken cancellationToken) =>
        dbContext.Set<DepositDeduction>().SingleOrDefaultAsync(
            deduction => deduction.LeaseId == leaseId && deduction.Status == FundEntryStatus.Active, cancellationToken);

    public Task<long> SumPaidAsync(long billId, CancellationToken cancellationToken) =>
        BillBalances.Of(dbContext).Where(balance => balance.BillId == billId).Select(balance => balance.PaidAmount).SingleAsync(cancellationToken);

    public async Task<IReadOnlyList<BillDebt>> ListDebtsAsync(long leaseId, CancellationToken cancellationToken) =>
        await BillBalances.Of(dbContext)
            .Where(balance => balance.LeaseId == leaseId && balance.DebtAmount > 0)
            .Select(balance => new BillDebt(balance.BillId, balance.Period, balance.DebtAmount))
            .ToListAsync(cancellationToken);

    public Task<string?> FindRoomCodeOfLeaseAsync(long propertyId, long leaseId, CancellationToken cancellationToken) =>
        (
            from lease in dbContext.Set<Lease>()
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where lease.Id == leaseId && room.PropertyId == propertyId
            select room.Code)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> HasActiveBillAsync(long leaseId, CancellationToken cancellationToken) =>
        dbContext.Set<Bill>().AnyAsync(bill => bill.LeaseId == leaseId && bill.Status == BillStatus.Active, cancellationToken);

    public void Add(MeterReading reading) => dbContext.Add(reading);

    public void Add(Bill bill) => dbContext.Add(bill);

    public void Add(DepositDeduction deduction) => dbContext.Add(deduction);

    public void RemoveLines(IReadOnlyList<BillLine> lines) => dbContext.RemoveRange(lines);
}
