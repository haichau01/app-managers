namespace AppManagers.Shared.Records;

/// <summary>Nhật ký thay đổi, mục 9.3 bảng nhat_ky. Chỉ thêm, không sửa, không xoá.</summary>
public sealed class AuditLog
{
    private AuditLog()
    {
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
