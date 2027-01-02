using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Domain.Access;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;
using Rental.Domain.Trash;

namespace Rental.Infrastructure.Repositories;

internal sealed class PropertyRepository(AppDbContext dbContext) : IPropertyRepository
{
    public Task<Property?> FindForUpdateAsync(long propertyId, CancellationToken cancellationToken) =>
        LockAsync(
            $"SELECT * FROM rental.properties WHERE id = {propertyId} AND deleted_at IS NULL FOR NO KEY UPDATE", cancellationToken);

    public Task<Property?> FindInTrashForUpdateAsync(long propertyId, CancellationToken cancellationToken) =>
        LockAsync(
            $"SELECT * FROM rental.properties WHERE id = {propertyId} AND deleted_at IS NOT NULL FOR NO KEY UPDATE", cancellationToken);

    public async Task<IReadOnlyList<long>> ListIdsInTrashSinceAsync(DateTimeOffset latestDeletedAt, CancellationToken cancellationToken) =>
        await dbContext.Set<Property>()
            .Where(property => property.DeletedAt <= latestDeletedAt)
            .OrderBy(property => property.Id)
            .Select(property => property.Id)
            .ToListAsync(cancellationToken);

    public Task<Room?> FindRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken) =>
        dbContext.Set<Room>().SingleOrDefaultAsync(
            room => room.Id == roomId && room.PropertyId == propertyId, cancellationToken);

    public Task<ServiceFee?> FindServiceFeeAsync(long propertyId, long serviceFeeId, CancellationToken cancellationToken) =>
        dbContext.Set<ServiceFee>().SingleOrDefaultAsync(fee => fee.Id == serviceFeeId && fee.PropertyId == propertyId, cancellationToken);

    public Task<bool> RoomHasLeasesAsync(long roomId, CancellationToken cancellationToken) =>
        dbContext.Set<Lease>().AnyAsync(lease => lease.RoomId == roomId, cancellationToken);

    public async Task DeleteWithAllDataAsync(long propertyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Cả những gì của khu đang ở Thùng rác (PF26)
        var roomIds = dbContext.Set<Room>().IgnoreQueryFilters().Where(room => room.PropertyId == propertyId).Select(room => room.Id);
        var tenantIds = dbContext.Set<Tenant>().IgnoreQueryFilters().Where(tenant => tenant.PropertyId == propertyId).Select(tenant => tenant.Id);
        var fundIds = dbContext.Set<Fund>().Where(fund => fund.PropertyId == propertyId).Select(fund => fund.Id);
        var leaseIds = dbContext.Set<Lease>().IgnoreQueryFilters().Where(lease => roomIds.Contains(lease.RoomId)).Select(lease => lease.Id);
        var billIds = dbContext.Set<Bill>().IgnoreQueryFilters().Where(bill => leaseIds.Contains(bill.LeaseId)).Select(bill => bill.Id);
        var entries = dbContext.Set<FundEntry>().IgnoreQueryFilters().Where(entry => fundIds.Contains(entry.FundId));

        // Tiền khu kia đã nhận hoặc đã chuyển là thật, nên phiếu của khu đó phải còn
        await dbContext.Set<FundEntry>().IgnoreQueryFilters()
            .Where(other => !fundIds.Contains(other.FundId) && entries.Any(entry => entry.Id == other.CounterpartEntryId))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(other => other.CounterpartEntryId, (long?)null)
                    .SetProperty(other => other.UpdatedAt, now),
                cancellationToken);

        // Dòng trỏ tới bảng khác thì xoá trước bảng đó. Thêm bảng của khu mà quên ở đây thì khoá ngoại chặn cả lần xoá
        await dbContext.Set<BillAllocation>().Where(allocation => billIds.Contains(allocation.BillId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<BillLine>().Where(line => billIds.Contains(line.BillId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<Bill>().IgnoreQueryFilters().Where(bill => leaseIds.Contains(bill.LeaseId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<DepositDeduction>().Where(deduction => leaseIds.Contains(deduction.LeaseId)).ExecuteDeleteAsync(cancellationToken);
        await entries.ExecuteDeleteAsync(cancellationToken);

        // Phiếu chuyển quỹ đã xoá từ khu này nằm cả ở khu kia và không còn khôi phục được nữa. Khu kia vẫn dùng nên phải ghi lại dòng đã xoá
        await new TrashTables<RentalTrashEntry, RentalPurgedRow>(dbContext).PurgeAsync<FundEntry>(
            "trash_entry_id IN (SELECT id FROM rental.trash_entries WHERE property_id = {0})"
            + " AND fund_id NOT IN (SELECT id FROM rental.funds WHERE property_id = {0})",
            cancellationToken,
            propertyId);

        await dbContext.Set<MeterReading>().Where(reading => roomIds.Contains(reading.RoomId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<LeaseServiceFee>().Where(fee => leaseIds.Contains(fee.LeaseId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<LeaseOccupant>().Where(occupant => leaseIds.Contains(occupant.LeaseId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<Lease>().IgnoreQueryFilters().Where(lease => roomIds.Contains(lease.RoomId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<TenantDocument>().Where(document => tenantIds.Contains(document.TenantId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<Tenant>().IgnoreQueryFilters().Where(tenant => tenant.PropertyId == propertyId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<ServiceFee>().IgnoreQueryFilters().Where(fee => fee.PropertyId == propertyId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<Fund>().Where(fund => fund.PropertyId == propertyId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<Room>().IgnoreQueryFilters().Where(room => room.PropertyId == propertyId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<RentalTrashEntry>().Where(entry => entry.PropertyId == propertyId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<PropertyManager>().Where(manager => manager.PropertyId == propertyId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Set<Property>().Where(property => property.Id == propertyId).ExecuteDeleteAsync(cancellationToken);
    }

    public void Add(Property property) => dbContext.Add(property);

    public void Add(Room room) => dbContext.Add(room);

    public void Add(ServiceFee serviceFee) => dbContext.Add(serviceFee);

    public void Add(Fund fund) => dbContext.Add(fund);

    // FOR NO KEY UPDATE: không chặn việc kiểm tra khoá ngoại của dòng trỏ tới khu
    private Task<Property?> LockAsync(FormattableString selectForUpdate, CancellationToken cancellationToken)
    {
        // Khoá ngoài transaction thì mở ngay sau câu lệnh, không chặn được việc ghi song song
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khoá nhà trọ phải nằm trong RunInTransactionAsync.");
        }

        return dbContext.Set<Property>().FromSql(selectForUpdate).SingleOrDefaultAsync(cancellationToken);
    }
}
