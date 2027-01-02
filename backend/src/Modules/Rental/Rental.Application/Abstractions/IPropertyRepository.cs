using Rental.Domain.Cashbook;
using Rental.Domain.Properties;

namespace Rental.Application.Abstractions;

/// <summary>Nạp để sửa và thêm khu, phòng, phí, quỹ của khu. Phần đọc ở <see cref="IPropertyQueries"/>.</summary>
public interface IPropertyRepository
{
    /// <summary>Khoá dòng khu đến hết transaction (FOR NO KEY UPDATE). Khu trong Thùng rác thì như không có.</summary>
    Task<Property?> FindForUpdateAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Như <see cref="FindForUpdateAsync"/>, chỉ với khu trong Thùng rác.</summary>
    Task<Property?> FindInTrashForUpdateAsync(long propertyId, CancellationToken cancellationToken);

    Task<IReadOnlyList<long>> ListIdsInTrashSinceAsync(DateTimeOffset latestDeletedAt, CancellationToken cancellationToken);

    /// <summary>Phòng đã xoá mềm của đúng khu này.</summary>
    Task<Room?> FindDeletedRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken);

    /// <summary>Phòng của đúng khu này; phòng của khu khác, phòng đã xoá thì như không có.</summary>
    Task<Room?> FindRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken);

    /// <summary>Phí của đúng khu này; phí của khu khác thì như không có.</summary>
    Task<ServiceFee?> FindServiceFeeAsync(long propertyId, long serviceFeeId, CancellationToken cancellationToken);

    /// <summary>Kể cả hợp đồng đã kết thúc, đã xoá.</summary>
    Task<bool> RoomHasLeasesAsync(long roomId, CancellationToken cancellationToken);

    /// <summary>Phòng không còn hợp đồng hiệu lực, nợ, cọc đang giữ.</summary>
    Task<bool> IsRoomSettledAsync(long roomId, CancellationToken cancellationToken);

    /// <summary>
    /// Xoá khu và mọi dòng thuộc khu, trừ nhật ký (PF25). Phiếu chuyển quỹ ở khu kia giữ nguyên số tiền, chỉ bỏ nối với phiếu bị xoá.
    /// Xoá ngay trong transaction đang mở, không chờ SaveChanges.
    /// </summary>
    Task DeleteWithAllDataAsync(long propertyId, DateTimeOffset now, CancellationToken cancellationToken);

    void Add(Property property);

    void Add(Room room);

    void Remove(Room room);

    void Add(ServiceFee serviceFee);

    void Add(Fund fund);
}
