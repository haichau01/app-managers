using Rental.Domain.Cashbook;
using Rental.Domain.Properties;

namespace Rental.Application.Abstractions;

/// <summary>Nạp để sửa và thêm khu, phòng, phí, quỹ của khu. Phần đọc ở <see cref="IPropertyQueries"/>.</summary>
public interface IPropertyRepository
{
    /// <summary>Khoá dòng khu đến hết transaction (FOR NO KEY UPDATE).</summary>
    Task<Property?> FindForUpdateAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Phòng của đúng khu này; phòng của khu khác thì như không có.</summary>
    Task<Room?> FindRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken);

    /// <summary>Phí của đúng khu này; phí của khu khác thì như không có.</summary>
    Task<ServiceFee?> FindServiceFeeAsync(long propertyId, long serviceFeeId, CancellationToken cancellationToken);

    /// <summary>Kể cả hợp đồng đã kết thúc, đã xoá.</summary>
    Task<bool> RoomHasLeasesAsync(long roomId, CancellationToken cancellationToken);

    void Add(Property property);

    void Add(Room room);

    void Remove(Room room);

    void Add(ServiceFee serviceFee);

    void Add(Fund fund);
}
