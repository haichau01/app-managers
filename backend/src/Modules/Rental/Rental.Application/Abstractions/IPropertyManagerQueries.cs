using Rental.Application.Access;
using Rental.Application.Administration;

namespace Rental.Application.Abstractions;

public interface IPropertyManagerQueries
{
    /// <summary>Người này vào được khu nào; không vào được phòng trọ thì trả null (mục 17.2).</summary>
    Task<RentalUser?> FindRentalUserAsync(long userId, CancellationToken cancellationToken);

    /// <summary>Mọi người được giao khu, theo thứ tự giao, rồi quản lý khu chưa có khu nào (PM14).</summary>
    Task<IReadOnlyList<PropertyManagerSummary>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Chủ tiệm chưa được giao khu nào, để chọn ở "Giao khu cho chủ tiệm".</summary>
    Task<IReadOnlyList<AssignableOwner>> ListAssignableOwnersAsync(CancellationToken cancellationToken);
}
