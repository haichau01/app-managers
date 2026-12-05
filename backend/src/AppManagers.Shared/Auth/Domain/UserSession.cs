namespace AppManagers.Shared.Auth.Domain;

/// <summary>Phiên đăng nhập, mục 9.3 bảng phien_dang_nhap. Mỗi thiết bị một phiên đang mở.</summary>
public sealed class UserSession
{
    // Mục 9.3: quá 30 ngày không dùng thì phiên hết hạn
    public static readonly TimeSpan IdleLimit = TimeSpan.FromDays(30);

    private UserSession()
    {
    }

    /// <param name="tokenHash">SHA-256 của mã phiên; mã phiên gốc chỉ nằm trong cookie trên máy.</param>
    public static UserSession Start(long userId, long deviceId, string tokenHash, DateTimeOffset now) => new()
    {
        UserId = userId,
        DeviceId = deviceId,
        TokenHash = tokenHash,
        LastUsedAt = now,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public static bool HasExpired(DateTimeOffset lastUsedAt, DateTimeOffset now) => now - lastUsedAt >= IdleLimit;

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
