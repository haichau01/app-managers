using AppManagers.Shared.Abstractions;
using Rental.Application.Abstractions;
using Rental.Domain.Common;
using Rental.Domain.Properties;

namespace Rental.Application.Access;

/// <summary>
/// Nơi duy nhất quyết định ai vào khu nào (mục 17.2). Mọi use case của khu gọi một trong hai hàm
/// <see cref="EnsureCanReadAsync"/>, <see cref="LockForWriteAsync"/> trước khi làm việc khác.
/// </summary>
public sealed class RentalAccess(
    ICurrentUser currentUser,
    IPropertyManagerQueries managers,
    IPropertyQueries properties,
    IPropertyRepository propertyRepository)
{
    private RentalUser? _rentalUser;

    /// <summary>Tra lại ở mỗi yêu cầu: bỏ giao khu thì mất quyền từ yêu cầu kế tiếp. Trong một yêu cầu chỉ tra một lần.</summary>
    /// <returns>Null khi người này không vào được phòng trọ.</returns>
    public async Task<RentalUser?> FindRentalUserAsync(CancellationToken cancellationToken)
    {
        if (_rentalUser is null && currentUser.UserId is { } userId)
        {
            _rentalUser = await managers.FindRentalUserAsync(userId, cancellationToken);
        }

        return _rentalUser;
    }

    public async Task<RentalAccessView> GetViewAsync(CancellationToken cancellationToken)
    {
        var user = await FindRentalUserAsync(cancellationToken);
        return user is null
            ? new RentalAccessView(IsSuperAdmin: false, [])
            : new RentalAccessView(user.IsSuperAdmin, await properties.ListChoicesAsync(user.PropertyId, cancellationToken));
    }

    public async Task EnsureCanReadAsync(long propertyId, CancellationToken cancellationToken)
    {
        await EnsureCanOpenAsync(propertyId, cancellationToken);
        if (!await properties.ExistsAsync(propertyId, cancellationToken))
        {
            throw RentalErrors.PropertyNotFound();
        }
    }

    /// <summary>
    /// Khoá dòng khu đến hết transaction, rồi mới xem chế độ bảo trì: bật bảo trì phải chờ việc đang ghi xong, và việc ghi sau đó
    /// bị từ chối. Việc ghi trong một khu chạy lần lượt; mỗi khu chỉ vài người dùng nên không phải chờ nhau đáng kể.
    /// </summary>
    public async Task<Property> LockForWriteAsync(long propertyId, CancellationToken cancellationToken)
    {
        var user = await EnsureCanOpenAsync(propertyId, cancellationToken);
        var property = await propertyRepository.FindForUpdateAsync(propertyId, cancellationToken) ?? throw RentalErrors.PropertyNotFound();
        if (property.IsUnderMaintenance && !user.IsSuperAdmin)
        {
            throw RentalErrors.PropertyUnderMaintenance();
        }

        return property;
    }

    /// <summary>
    /// Khoá mọi khu của một việc ghi, theo id tăng dần: hai lần chuyển quỹ ngược chiều giữa hai khu không chờ chéo nhau. Mọi
    /// việc ghi quỹ đều qua khoá khu, nên không cần khoá thêm từng quỹ (mục 17.9).
    /// </summary>
    public async Task<IReadOnlyDictionary<long, Property>> LockAllForWriteAsync(
        IEnumerable<long> propertyIds, CancellationToken cancellationToken)
    {
        var locked = new Dictionary<long, Property>();
        foreach (var propertyId in propertyIds.Distinct().Order())
        {
            locked[propertyId] = await LockForWriteAsync(propertyId, cancellationToken);
        }

        return locked;
    }

    public async Task<bool> IsSuperAdminAsync(CancellationToken cancellationToken) =>
        await FindRentalUserAsync(cancellationToken) is { IsSuperAdmin: true };

    private async Task<RentalUser> EnsureCanOpenAsync(long propertyId, CancellationToken cancellationToken)
    {
        var user = await FindRentalUserAsync(cancellationToken);
        return user is not null && user.CanOpen(propertyId) ? user : throw RentalErrors.PropertyNotFound();
    }
}
