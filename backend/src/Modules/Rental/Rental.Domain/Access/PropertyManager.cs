namespace Rental.Domain.Access;

/// <summary>
/// Dòng giao khu (mục 17.9, quan_ly_khu): quyền vào phòng trọ dựa vào dòng này, không dựa vào vai trò (D22).
/// Mỗi người dùng tối đa một khu. Bỏ giao thì xoá dòng; nhật ký giữ việc đã làm.
/// </summary>
public sealed class PropertyManager
{
    private PropertyManager()
    {
    }

    public static PropertyManager Create(long userId, long propertyId, DateTimeOffset now) => new()
    {
        UserId = userId,
        PropertyId = propertyId,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public long Id { get; private set; }

    public long UserId { get; private set; }

    public long PropertyId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void MoveTo(long propertyId, DateTimeOffset now)
    {
        PropertyId = propertyId;
        UpdatedAt = now;
    }
}
