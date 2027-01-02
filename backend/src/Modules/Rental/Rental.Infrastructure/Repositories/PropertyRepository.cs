using AppManagers.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Repositories;

internal sealed class PropertyRepository(AppDbContext dbContext) : IPropertyRepository
{
    public Task<Property?> FindForUpdateAsync(long propertyId, CancellationToken cancellationToken)
    {
        // Khoá ngoài transaction thì mở ngay sau câu lệnh, không chặn được việc ghi song song
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khoá nhà trọ phải nằm trong RunInTransactionAsync.");
        }

        // FOR NO KEY UPDATE: không chặn việc kiểm tra khoá ngoại của dòng trỏ tới khu
        return dbContext.Set<Property>()
            .FromSql($"SELECT * FROM rental.properties WHERE id = {propertyId} AND deleted_at IS NULL FOR NO KEY UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<Room?> FindRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken) =>
        dbContext.Set<Room>().SingleOrDefaultAsync(
            room => room.Id == roomId && room.PropertyId == propertyId && room.DeletedAt == null, cancellationToken);

    public Task<ServiceFee?> FindServiceFeeAsync(long propertyId, long serviceFeeId, CancellationToken cancellationToken) =>
        dbContext.Set<ServiceFee>().SingleOrDefaultAsync(fee => fee.Id == serviceFeeId && fee.PropertyId == propertyId, cancellationToken);

    public Task<bool> RoomHasLeasesAsync(long roomId, CancellationToken cancellationToken) =>
        dbContext.Set<Lease>().AnyAsync(lease => lease.RoomId == roomId, cancellationToken);

    public Task<bool> IsRoomSettledAsync(long roomId, CancellationToken cancellationToken) =>
        AreSettledAsync(dbContext.Set<Lease>().Where(lease => lease.RoomId == roomId), cancellationToken);

    public async Task<bool> IsPropertySettledAsync(long propertyId, CancellationToken cancellationToken)
    {
        var leases = dbContext.Set<Lease>()
            .Where(lease => dbContext.Set<Room>().Any(room => room.Id == lease.RoomId && room.PropertyId == propertyId));
        var hasMoney = await dbContext.Set<Fund>().AnyAsync(
            fund => fund.PropertyId == propertyId
                && fund.OpeningBalance + dbContext.Set<FundEntry>()
                    .Where(entry => entry.FundId == fund.Id && entry.Status == FundEntryStatus.Active)
                    .Sum(entry => entry.Direction == FundDirection.In ? entry.Amount : -entry.Amount) != 0,
            cancellationToken);
        return !hasMoney && await AreSettledAsync(leases, cancellationToken);
    }

    public Task<bool> IsPropertyEmptyAsync(long propertyId, CancellationToken cancellationToken) =>
        EmptyProperties.Of(dbContext).AnyAsync(property => property.Id == propertyId, cancellationToken);

    public async Task RemoveEmptyAsync(Property property, CancellationToken cancellationToken)
    {
        dbContext.RemoveRange(await dbContext.Set<Fund>().Where(fund => fund.PropertyId == property.Id).ToListAsync(cancellationToken));
        dbContext.RemoveRange(await dbContext.Set<ServiceFee>().Where(fee => fee.PropertyId == property.Id).ToListAsync(cancellationToken));
        dbContext.Remove(property);
    }

    public void Add(Property property) => dbContext.Add(property);

    public void Add(Room room) => dbContext.Add(room);

    public void Remove(Room room) => dbContext.Remove(room);

    public void Add(ServiceFee serviceFee) => dbContext.Add(serviceFee);

    public void Add(Fund fund) => dbContext.Add(fund);

    private async Task<bool> AreSettledAsync(IQueryable<Lease> leases, CancellationToken cancellationToken) =>
        !await leases.AnyAsync(lease => lease.Status == LeaseStatus.Active, cancellationToken)
        && !await BillBalances.Of(dbContext).AnyAsync(
            balance => balance.DebtAmount > 0 && leases.Any(lease => lease.Id == balance.LeaseId), cancellationToken)
        && !await DepositBalances.Of(dbContext).AnyAsync(
            balance => balance.Held > 0 && leases.Any(lease => lease.Id == balance.LeaseId), cancellationToken);
}
