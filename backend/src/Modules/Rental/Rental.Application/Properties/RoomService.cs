using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Common;
using Rental.Application.Leasing;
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
    ILeasingQueries leasingQueries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<RoomListItem>> ListAsync(long propertyId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.ListRoomsAsync(propertyId, cancellationToken);
    }

    /// <summary>Phòng kèm hợp đồng đang hiệu lực (PM03).</summary>
    public async Task<RoomDetail> GetAsync(long propertyId, long roomId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        var room = await queries.FindRoomAsync(propertyId, roomId, cancellationToken) ?? throw RentalErrors.RoomNotFound();
        var lease = await leasingQueries.FindCurrentLeaseAsync(roomId, cancellationToken);
        var pastLeases = await leasingQueries.ListPastLeasesAsync(roomId, cancellationToken);
        var hasLeases = await properties.RoomHasLeasesAsync(roomId, cancellationToken);
        return new RoomDetail(
            room.Id, room.Code, room.FloorOrWing, room.Rent, room.MaxOccupants, room.Status, lease, pastLeases, hasLeases);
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

    /// <summary>Xoá hẳn phòng thêm nhầm: chỉ khi chưa từng có hợp đồng nào. Đã có thì dùng <see cref="SoftDeleteAsync"/>.</summary>
    public Task DeleteAsync(long propertyId, long roomId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Khoá khu: không có hợp đồng nào được tạo cho phòng này trong lúc đang xoá
                await access.LockForWriteAsync(propertyId, transactionToken);
                var room = await properties.FindRoomAsync(propertyId, roomId, transactionToken) ?? throw RentalErrors.RoomNotFound();
                if (await properties.RoomHasLeasesAsync(roomId, transactionToken))
                {
                    throw RentalErrors.RoomHasLeases();
                }

                properties.Remove(room);
                auditLogger.Log(propertyId, RentalAudit.DeleteRoom, RentalAudit.RoomsTable, roomId, RoomView.Of(room), null);
            },
            cancellationToken);

    /// <summary>Ẩn phòng đã từng cho thuê, giữ hợp đồng và hoá đơn cũ (PF24). Endpoint chỉ cho cấp cao nhất và quản trị.</summary>
    public Task SoftDeleteAsync(long propertyId, long roomId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var room = await properties.FindRoomAsync(propertyId, roomId, transactionToken) ?? throw RentalErrors.RoomNotFound();
                if (!await properties.IsRoomSettledAsync(roomId, transactionToken))
                {
                    throw RentalErrors.RoomNotSettled();
                }

                room.SoftDelete(timeProvider.GetUtcNow());
                auditLogger.Log(propertyId, RentalAudit.DeleteRoom, RentalAudit.RoomsTable, roomId, RoomView.Of(room), null);
            },
            cancellationToken);

    /// <summary>Đưa phòng đã xoá mềm trở lại (PF24). Số phòng đã có phòng khác dùng thì chỉ mục chặn, báo RoomCodeTaken.</summary>
    public Task RestoreAsync(long propertyId, long roomId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var room = await properties.FindDeletedRoomAsync(propertyId, roomId, transactionToken) ?? throw RentalErrors.RoomNotFound();
                room.Restore(timeProvider.GetUtcNow());
                auditLogger.Log(propertyId, RentalAudit.RestoreRoom, RentalAudit.RoomsTable, roomId, null, RoomView.Of(room));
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

/// <param name="Lease">Hợp đồng đang hiệu lực; null khi phòng trống hoặc đang sửa.</param>
public sealed record RoomListItem(
    long Id, string Code, string? FloorOrWing, long Rent, int MaxOccupants, string Status, RoomLeaseSummary? Lease);

/// <param name="DebtAmount">Còn nợ của mọi hoá đơn của hợp đồng (PF06).</param>
public sealed record RoomLeaseSummary(
    string MainTenantName, int OccupantCount, int VehicleCount, DateOnly StartDate, DateOnly? EndDate, long DebtAmount);

/// <param name="PastLeases">Lịch sử thuê (PM03), mới nhất trước.</param>
/// <param name="HasLeases">Từng có hợp đồng, kể cả hợp đồng đã xoá: chỉ xoá mềm được (PF24).</param>
public sealed record RoomDetail(
    long Id,
    string Code,
    string? FloorOrWing,
    long Rent,
    int MaxOccupants,
    string Status,
    LeaseView? CurrentLease,
    IReadOnlyList<PastLeaseView> PastLeases,
    bool HasLeases);
