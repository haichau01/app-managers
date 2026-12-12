namespace Rental.Domain.Records;

/// <summary>
/// Nhật ký phòng trọ, bảng riêng để chủ tiệm rửa xe không đọc được (D20). Chỉ thêm, không sửa, không xoá.
/// Mọi dòng thuộc đúng một khu, để quản lý khu chỉ thấy khu của mình.
/// </summary>
public sealed class RentalAuditLog
{
    private RentalAuditLog()
    {
    }

    public static RentalAuditLog Create(
        long propertyId,
        long userId,
        string action,
        string entityType,
        long entityId,
        string? oldValues,
        string? newValues,
        DateTimeOffset createdAt) => new()
    {
        PropertyId = propertyId,
        UserId = userId,
        Action = action,
        EntityType = entityType,
        EntityId = entityId,
        OldValues = oldValues,
        NewValues = newValues,
        CreatedAt = createdAt,
    };

    public long Id { get; private set; }

    public long PropertyId { get; private set; }

    public long UserId { get; private set; }

    public string Action { get; private set; } = null!;

    public string EntityType { get; private set; } = null!;

    public long EntityId { get; private set; }

    /// <summary>JSON trước khi đổi; không ghi mật khẩu, số CCCD (mục 17.8).</summary>
    public string? OldValues { get; private set; }

    public string? NewValues { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
