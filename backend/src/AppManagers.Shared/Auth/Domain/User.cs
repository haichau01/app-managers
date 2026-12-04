namespace AppManagers.Shared.Auth.Domain;

/// <summary>Người dùng, mục 9.3 bảng nguoi_dung.</summary>
public sealed class User
{
    private User()
    {
    }

    public long Id { get; private set; }

    public string Username { get; private set; } = null!;

    public string DisplayName { get; private set; } = null!;

    /// <summary>Không đọc ngược lại được mật khẩu; không bao giờ gửi ra API hay ghi log.</summary>
    public string PasswordHash { get; private set; } = null!;

    public UserRole Role { get; private set; }

    public UserStatus Status { get; private set; }

    /// <summary>Số lần sai liên tiếp; sai 5 lần thì khoá tạm 15 phút (mục 9.3).</summary>
    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
