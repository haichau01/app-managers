namespace AppManagers.Shared.Auth.Domain;

/// <summary>
/// Số lần nhập sai mật khẩu liên tiếp và khoá tạm (M01, mục 9.3). Một chỗ cho quy tắc, dùng cho người dùng có thật
/// và cho tên không có thật (T23), để hai bên báo khoá cùng lúc.
/// </summary>
public readonly record struct FailedLogins(int Count, DateTimeOffset? LockedUntil)
{
    public static readonly FailedLogins None = new(0, null);

    public bool IsLocked(DateTimeOffset now) => LockedUntil > now;

    /// <summary>Lần thứ <see cref="User.MaxFailedLogins"/> liên tiếp thì khoá <see cref="User.TemporaryLockMinutes"/> phút.</summary>
    public FailedLogins AfterFailure(DateTimeOffset now)
    {
        // Mục 9.3: hết khoá tạm thì số lần sai về 0, đếm lại từ đầu
        var previousCount = LockedUntil <= now ? 0 : Count;
        var count = previousCount + 1;
        var lockedUntil = count >= User.MaxFailedLogins ? now + User.TemporaryLockDuration : (DateTimeOffset?)null;
        return new FailedLogins(count, lockedUntil);
    }
}
