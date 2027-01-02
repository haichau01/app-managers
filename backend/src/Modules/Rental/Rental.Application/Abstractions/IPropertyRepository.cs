using Rental.Domain.Cashbook;
using Rental.Domain.Properties;

namespace Rental.Application.Abstractions;

/// <summary>Nạp để sửa và thêm khu, phòng, phí, quỹ của khu. Phần đọc ở <see cref="IPropertyQueries"/>.</summary>
public interface IPropertyRepository
{
    /// <summary>Khoá dòng khu đến hết transaction (FOR NO KEY UPDATE). Khu đã xoá thì như không có.</summary>
    Task<Property?> FindForUpdateAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Phòng của đúng khu này; phòng của khu khác, phòng đã xoá thì như không có.</summary>
    Task<Room?> FindRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken);

    /// <summary>Phí của đúng khu này; phí của khu khác thì như không có.</summary>
    Task<ServiceFee?> FindServiceFeeAsync(long propertyId, long serviceFeeId, CancellationToken cancellationToken);

    /// <summary>Kể cả hợp đồng đã kết thúc, đã xoá.</summary>
    Task<bool> RoomHasLeasesAsync(long roomId, CancellationToken cancellationToken);

    /// <summary>Phòng không còn hợp đồng hiệu lực, nợ, cọc đang giữ.</summary>
    Task<bool> IsRoomSettledAsync(long roomId, CancellationToken cancellationToken);

    /// <summary>Khu không còn hợp đồng hiệu lực, nợ, cọc đang giữ, và mọi quỹ bằng 0.</summary>
    Task<bool> IsPropertySettledAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Khu chưa có phòng, khách, phiếu quỹ, người được giao, số dư ban đầu (PF25).</summary>
    Task<bool> IsPropertyEmptyAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Xoá hẳn khu trống cùng quỹ và phí dịch vụ của khu.</summary>
    Task RemoveEmptyAsync(Property property, CancellationToken cancellationToken);

    void Add(Property property);

    void Add(Room room);

    void Remove(Room room);

    void Add(ServiceFee serviceFee);

    void Add(Fund fund);
}
