using Rental.Application.Access;
using Rental.Application.Administration;
using Rental.Application.Properties;

namespace Rental.Application.Abstractions;

/// <summary>Phần đọc của khu trọ; không kiểm tra quyền, use case kiểm tra trước bằng <see cref="RentalAccess"/>.</summary>
public interface IPropertyQueries
{
    Task<bool> ExistsAsync(long propertyId, CancellationToken cancellationToken);

    /// <param name="propertyId">Null là mọi khu.</param>
    Task<IReadOnlyList<PropertyChoice>> ListChoicesAsync(long? propertyId, CancellationToken cancellationToken);

    Task<PropertyView?> FindAsync(long propertyId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoomListItem>> ListRoomsAsync(long propertyId, CancellationToken cancellationToken);

    Task<RoomView?> FindRoomAsync(long propertyId, long roomId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ServiceFeeView>> ListServiceFeesAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Danh sách khu ở trang quản trị (PM14).</summary>
    Task<IReadOnlyList<PropertySummary>> ListSummariesAsync(CancellationToken cancellationToken);

    /// <summary>Khu, phòng và hoá đơn đã xoá còn khôi phục được, mới xoá trước (PM14).</summary>
    /// <param name="billsDeletedAfter">Hoá đơn xoá trước lúc này đã hết hạn khôi phục (PF26).</param>
    Task<RentalTrash> ListTrashAsync(DateTimeOffset billsDeletedAfter, CancellationToken cancellationToken);
}
