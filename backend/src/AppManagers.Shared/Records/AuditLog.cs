namespace AppManagers.Shared.Records;

/// <summary>Nhật ký thay đổi, mục 9.3 bảng nhat_ky. Chỉ thêm, không sửa, không xoá.</summary>
public sealed class AuditLog
{
    private AuditLog()
    {
    }

    /// <summary>
    /// Dòng nhật ký mới. Người dùng chỉ có khi nguồn là người dùng, giống ràng buộc ck_audit_logs_user_matches_actor_type (T3).
    /// </summary>
    public static AuditLog Create(
        ActorType actorType,
        long? userId,
        string action,
        string entityType,
        long entityId,
        string? oldValues,
        string? newValues,
        DateTimeOffset createdAt)
    {
        if ((actorType == ActorType.User) != userId.HasValue)
        {
            throw new ArgumentException("Nhật ký có người dùng khi và chỉ khi nguồn là người dùng.", nameof(userId));
        }

        return new AuditLog
        {
            ActorType = actorType,
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValues = oldValues,
            NewValues = newValues,
            CreatedAt = createdAt,
        };
    }

    public long Id { get; private set; }

    public ActorType ActorType { get; private set; }

    /// <summary>Chỉ có khi <see cref="ActorType.User"/>.</summary>
    public long? UserId { get; private set; }

    public string Action { get; private set; } = null!;

    public string EntityType { get; private set; } = null!;

    public long EntityId { get; private set; }

    /// <summary>JSON trước khi đổi; không ghi mật khẩu.</summary>
    public string? OldValues { get; private set; }

    /// <summary>JSON sau khi đổi; không ghi mật khẩu.</summary>
    public string? NewValues { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
