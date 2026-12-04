namespace AppManagers.Shared.Auth.Domain;

/// <summary>Phiên đăng nhập, mục 9.3 bảng phien_dang_nhap. Mỗi thiết bị một phiên đang mở.</summary>
public sealed class UserSession
{
    private UserSession()
    {
    }

    public long Id { get; private set; }

    public long UserId { get; private set; }

    public long DeviceId { get; private set; }

    /// <summary>SHA-256 của mã phiên; không lưu mã phiên gốc.</summary>
    public string TokenHash { get; private set; } = null!;

    /// <summary>Quá 30 ngày không dùng thì phiên hết hạn.</summary>
    public DateTimeOffset LastUsedAt { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
