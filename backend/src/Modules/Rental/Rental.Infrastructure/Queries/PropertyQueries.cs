using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Administration;
using Rental.Application.Common;
using Rental.Application.Properties;
using Rental.Domain.Access;
using Rental.Domain.Billing;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Queries;

internal sealed class PropertyQueries(AppDbContext dbContext) : IPropertyQueries
{
    private IQueryable<Property> Properties => dbContext.Set<Property>().AsNoTracking().Where(property => property.DeletedAt == null);

    private IQueryable<Room> Rooms => dbContext.Set<Room>().AsNoTracking().Where(room => room.DeletedAt == null);

    public Task<bool> ExistsAsync(long propertyId, CancellationToken cancellationToken) =>
        Properties.AnyAsync(property => property.Id == propertyId, cancellationToken);

    public async Task<IReadOnlyList<PropertyChoice>> ListChoicesAsync(long? propertyId, CancellationToken cancellationToken) =>
        await Properties
            .Where(property => propertyId == null || property.Id == propertyId)
            .OrderBy(property => property.Id)
            .Select(property => new PropertyChoice(property.Id, property.Code, property.Name, property.UnderMaintenanceSince))
            .ToListAsync(cancellationToken);

    public async Task<PropertyView?> FindAsync(long propertyId, CancellationToken cancellationToken) =>
        await Properties.SingleOrDefaultAsync(property => property.Id == propertyId, cancellationToken) is { } property
            ? PropertyView.Of(property)
            : null;

    public async Task<IReadOnlyList<RoomListItem>> ListRoomsAsync(long propertyId, CancellationToken cancellationToken)
    {
        // Mã ngắn trước mã dài, để phòng 101 đứng trước 1001
        var rows = await Rooms
            .Where(room => room.PropertyId == propertyId)
            .OrderBy(room => room.Code.Length)
            .ThenBy(room => room.Code)
            .Select(room => new
            {
                Room = room,
                Lease = (
                    from lease in dbContext.Set<Lease>()
                    join tenant in dbContext.Set<Tenant>() on lease.MainTenantId equals tenant.Id
                    where lease.RoomId == room.Id && lease.Status == LeaseStatus.Active
                    select new RoomLeaseSummary(
                        tenant.FullName,
                        lease.OccupantCount,
                        lease.VehicleCount,
                        lease.StartDate,
                        lease.EndDate,
                        BillBalances.Of(dbContext).Where(balance => balance.LeaseId == lease.Id).Sum(balance => balance.DebtAmount)))
                    .SingleOrDefault(),
            })
            .ToListAsync(cancellationToken);
        return
        [
            .. rows.Select(row => new RoomListItem(
                row.Room.Id,
                row.Room.Code,
                row.Room.FloorOrWing,
                row.Room.Rent,
                row.Room.MaxOccupants,
                EnumNames.Of(row.Room.Status),
                row.Lease)),
        ];
    }

    public async Task<RoomView?> FindRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken)
    {
        var room = await Rooms
            .SingleOrDefaultAsync(room => room.Id == roomId && room.PropertyId == propertyId, cancellationToken);
        return room is null ? null : RoomView.Of(room);
    }

    public async Task<IReadOnlyList<ServiceFeeView>> ListServiceFeesAsync(long propertyId, CancellationToken cancellationToken)
    {
        var fees = await dbContext.Set<ServiceFee>()
            .AsNoTracking()
            .Where(fee => fee.PropertyId == propertyId)
            .OrderByDescending(fee => fee.IsActive)
            .ThenBy(fee => fee.Id)
            .ToListAsync(cancellationToken);
        return [.. fees.Select(ServiceFeeView.Of)];
    }

    public async Task<IReadOnlyList<PropertySummary>> ListSummariesAsync(CancellationToken cancellationToken)
    {
        // Người vào được khu: không tính tài khoản bị khoá, chủ tiệm đã bị hạ thành thu ngân
        var managers = await (
            from manager in dbContext.Set<PropertyManager>()
            join user in dbContext.Set<User>() on manager.UserId equals user.Id
            where user.Status == UserStatus.Active && user.Role != UserRole.Cashier
            orderby manager.Id
            select new { manager.PropertyId, user.LastName, user.FirstName })
            .ToListAsync(cancellationToken);
        var managerNames = managers.ToLookup(row => row.PropertyId, row => User.ComposeFullName(row.LastName, row.FirstName));

        var rows = await Properties
            .OrderBy(property => property.Id)
            .Select(property => new
            {
                property.Id,
                property.Code,
                property.Name,
                property.Address,
                property.UnderMaintenanceSince,
                RoomCount = Rooms.Count(room => room.PropertyId == property.Id),
                OccupiedRoomCount = Rooms.Count(room => room.PropertyId == property.Id && room.Status == RoomStatus.Occupied),
            })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.Select(row => new PropertySummary(
                row.Id, row.Code, row.Name, row.Address, row.RoomCount, row.OccupiedRoomCount, [.. managerNames[row.Id]], row.UnderMaintenanceSince)),
        ];
    }

    public async Task<RentalTrash> ListTrashAsync(DateTimeOffset billsDeletedAfter, CancellationToken cancellationToken)
    {
        var properties = await (
            from property in dbContext.Set<Property>()
            join user in dbContext.Set<User>() on property.DeletedById equals user.Id
            where property.DeletedAt != null
            orderby property.DeletedAt descending
            select new { property.Id, property.Code, property.Name, DeletedAt = property.DeletedAt!.Value, user.LastName, user.FirstName })
            .ToListAsync(cancellationToken);
        var rooms = await (
            from room in dbContext.Set<Room>()
            join property in Properties on room.PropertyId equals property.Id
            where room.DeletedAt != null
            orderby room.DeletedAt descending
            select new DeletedRoom(room.Id, room.Code, property.Id, property.Name, room.DeletedAt!.Value))
            .ToListAsync(cancellationToken);

        var bills = await (
            from bill in dbContext.Set<Bill>().IgnoreQueryFilters()
            join lease in dbContext.Set<Lease>() on bill.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            join property in Properties on room.PropertyId equals property.Id
            join user in dbContext.Set<User>() on bill.DeletedById equals user.Id
            where bill.DeletedAt > billsDeletedAfter
            orderby bill.DeletedAt descending
            select new
            {
                bill.Id,
                bill.Code,
                RoomCode = room.Code,
                bill.Period,
                bill.TotalAmount,
                PropertyId = property.Id,
                PropertyName = property.Name,
                DeletedAt = bill.DeletedAt!.Value,
                user.LastName,
                user.FirstName,
            })
            .ToListAsync(cancellationToken);

        return new RentalTrash(
            [
                .. properties.Select(row => new DeletedProperty(
                    row.Id,
                    row.Code,
                    row.Name,
                    row.DeletedAt,
                    User.ComposeFullName(row.LastName, row.FirstName),
                    row.DeletedAt + Property.TrashRetention)),
            ],
            rooms,
            [
                .. bills.Select(row => new DeletedBill(
                    row.Id,
                    row.Code,
                    row.RoomCode,
                    BillingPeriod.Of(row.Period).ToString(),
                    row.TotalAmount,
                    row.PropertyId,
                    row.PropertyName,
                    row.DeletedAt,
                    User.ComposeFullName(row.LastName, row.FirstName),
                    row.DeletedAt + Bill.TrashRetention)),
            ]);
    }
}
