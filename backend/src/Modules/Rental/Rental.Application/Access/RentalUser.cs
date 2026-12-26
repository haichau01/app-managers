namespace Rental.Application.Access;

/// <param name="PropertyId">Khu được giao; null khi là cấp cao nhất hoặc quản trị, vào mọi khu.</param>
public sealed record RentalUser(long UserId, long? PropertyId)
{
    /// <summary>Quyền cấp cao nhất ở phòng trọ; quản trị cũng có (mục 17.2).</summary>
    public bool IsSuperAdmin => PropertyId is null;

    public bool CanOpen(long propertyId) => IsSuperAdmin || PropertyId == propertyId;
}

/// <summary>Khu người dùng vào được, đủ để React vẽ menu và nơi chọn khu.</summary>
public sealed record PropertyChoice(long Id, string Code, string Name, DateTimeOffset? UnderMaintenanceSince);

/// <param name="IsSuperAdmin">Vào mọi khu và trang quản trị phòng trọ PM14: cấp cao nhất và quản trị.</param>
/// <param name="Properties">Trống khi người này không vào được phòng trọ, hoặc chưa có khu nào.</param>
public sealed record RentalAccessView(bool IsSuperAdmin, IReadOnlyList<PropertyChoice> Properties);
