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
            .FromSql($"SELECT * FROM rental.properties WHERE id = {propertyId} FOR NO KEY UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<Room?> FindRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken) =>
        dbContext.Set<Room>().SingleOrDefaultAsync(room => room.Id == roomId && room.PropertyId == propertyId, cancellationToken);

    public Task<ServiceFee?> FindServiceFeeAsync(long propertyId, long serviceFeeId, CancellationToken cancellationToken) =>
        dbContext.Set<ServiceFee>().SingleOrDefaultAsync(fee => fee.Id == serviceFeeId && fee.PropertyId == propertyId, cancellationToken);

    public Task<bool> RoomHasLeasesAsync(long roomId, CancellationToken cancellationToken) =>
        dbContext.Set<Lease>().AnyAsync(lease => lease.RoomId == roomId, cancellationToken);

    public void Add(Property property) => dbContext.Add(property);

    public void Add(Room room) => dbContext.Add(room);

    public void Remove(Room room) => dbContext.Remove(room);

    public void Add(ServiceFee serviceFee) => dbContext.Add(serviceFee);

    public void Add(Fund fund) => dbContext.Add(fund);
}
