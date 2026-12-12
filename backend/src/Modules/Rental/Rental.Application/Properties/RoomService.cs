using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Common;
using Rental.Application.Records;
using Rental.Domain.Common;
using Rental.Domain.Properties;

namespace Rental.Application.Properties;

/// <summary>Phòng của một khu (PF02, PM02, PM05). Mã phòng trùng trong khu thì chỉ mục chặn, UnitOfWork đổi thành RoomCodeTaken.</summary>
public sealed class RoomService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    IPropertyRepository properties,
    IPropertyQueries queries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<RoomView>> ListAsync(long propertyId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.ListRoomsAsync(propertyId, cancellationToken);
    }

    public async Task<RoomView> GetAsync(long propertyId, long roomId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.FindRoomAsync(propertyId, roomId, cancellationToken) ?? throw RentalErrors.RoomNotFound();
    }

    /// <returns>Id của phòng mới.</returns>
    public Task<long> CreateAsync(long propertyId, RoomInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var room = Room.Create(propertyId, input.ToDetails(), input.IsUnderRepair, timeProvider.GetUtcNow());
                properties.Add(room);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                var values = new { room.Code, room.FloorOrWing, room.Rent, room.MaxOccupants, room.Status };
                auditLogger.Log(propertyId, RentalAudit.CreateRoom, RentalAudit.RoomsTable, room.Id, null, values);
                return room.Id;
            },
            cancellationToken);

    public Task UpdateAsync(long propertyId, long roomId, RoomInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var room = await properties.FindRoomAsync(propertyId, roomId, transactionToken) ?? throw RentalErrors.RoomNotFound();
                var before = RoomView.Of(room);

                room.Update(input.ToDetails(), input.IsUnderRepair, timeProvider.GetUtcNow());

                // Ghi cả phòng, không chỉ trường đổi, để dòng nhật ký đọc được là phòng nào
                var after = RoomView.Of(room);
                if (before != after)
                {
                    auditLogger.Log(propertyId, RentalAudit.UpdateRoom, RentalAudit.RoomsTable, roomId, before, after);
                }
            },
            cancellationToken);
}

/// <param name="IsUnderRepair">Đang sửa; không thì Trống. Đang thuê do hợp đồng đặt.</param>
public sealed record RoomInput(string? Code, string? FloorOrWing, long? Rent, int? MaxOccupants, bool IsUnderRepair)
{
    internal RoomDetails ToDetails() => RoomDetails.Create(Code ?? "", FloorOrWing, Rent, MaxOccupants);
}

/// <param name="Status">VACANT, OCCUPIED hoặc UNDER_REPAIR.</param>
public sealed record RoomView(long Id, string Code, string? FloorOrWing, long Rent, int MaxOccupants, string Status)
{
    public static RoomView Of(Room room) => 
        new(room.Id, room.Code, room.FloorOrWing, room.Rent, room.MaxOccupants, EnumNames.Of(room.Status));
}
