using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Auth.Domain;

/// <summary>Người dùng, mục 9.3 bảng nguoi_dung.</summary>
public sealed partial class User
{
    // Mục 7, M20: tên đăng nhập 4–30 ký tự, không dấu; mật khẩu từ 8 ký tự
    public const int MinPasswordLength = 8;

    // Băm mật khẩu tốn nhiều phép tính theo độ dài; chặn chuỗi rất dài để không ai làm máy chủ chậm bằng một lần đăng nhập
    public const int MaxPasswordLength = 128;

    public const int MaxDisplayNameLength = 100;

    // M01: sai 5 lần liên tiếp thì khoá 15 phút
    public const int MaxFailedLogins = 5;

    public const int TemporaryLockMinutes = 15;

    public static readonly TimeSpan TemporaryLockDuration = TimeSpan.FromMinutes(TemporaryLockMinutes);

    private User()
    {
    }

    /// <summary>Chủ tiệm đầu tiên, tạo bằng lệnh init (T2). Mật khẩu đã băm và đã kiểm tra bằng <see cref="EnsurePasswordAllowed"/>.</summary>
    public static User CreateOwner(string username, string displayName, string passwordHash, DateTimeOffset now)
    {
        var normalizedUsername = NormalizeUsername(username);
        EnsureUsernameAllowed(normalizedUsername);

        return new User
        {
            Username = normalizedUsername,
            DisplayName = NameRules.RequireName(displayName, MaxDisplayNameLength, "Tên người dùng"),
            PasswordHash = passwordHash,
            Role = UserRole.Owner,
            Status = UserStatus.Active,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>T19: tên đăng nhập không phân biệt hoa thường; lưu và tìm bằng chữ thường.</summary>
    public const string PasswordTooShortCode = "PASSWORD_TOO_SHORT";
    public const string PasswordTooLongCode = "PASSWORD_TOO_LONG";

    public static string NormalizeUsername(string username) => username.Trim().ToLowerInvariant();

    /// <summary>Kiểm tra trước khi băm, vì sau khi băm không biết mật khẩu dài bao nhiêu.</summary>
    public static void EnsurePasswordAllowed(string password)
    {
        if (password.Length < MinPasswordLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                PasswordTooShortCode,
                $"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự.");
        }

        if (password.Length > MaxPasswordLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                PasswordTooLongCode,
                $"Mật khẩu dài tối đa {MaxPasswordLength} ký tự.");
        }
    }

    public bool IsTemporarilyLocked(DateTimeOffset now) => LockedUntil > now;

    public bool IsLockedByOwner => Status == UserStatus.Locked;

    /// <summary>Lần thứ <see cref="MaxFailedLogins"/> liên tiếp thì khoá tạm (M01).</summary>
    public void RecordFailedLogin(DateTimeOffset now)
    {
        // Mục 9.3: hết khoá tạm thì số lần sai về 0, đếm lại từ đầu
        if (LockedUntil <= now)
        {
            FailedLoginCount = 0;
            LockedUntil = null;
        }

        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedLogins)
        {
            LockedUntil = now + TemporaryLockDuration;
        }

        UpdatedAt = now;
    }

    public void RecordSuccessfulLogin(DateTimeOffset now)
    {
        FailedLoginCount = 0;
        LockedUntil = null;
        UpdatedAt = now;
    }

    /// <summary>Đổi mật khẩu của chính mình, hoặc băm lại mật khẩu cũ bằng cách băm mới hơn.</summary>
    public void ReplacePasswordHash(string passwordHash, DateTimeOffset now)
    {
        PasswordHash = passwordHash;
        UpdatedAt = now;
    }

    /// <summary>Chủ tiệm hoặc admin đặt lại mật khẩu: số lần sai về 0, xoá khoá tạm (mục 9.3).</summary>
    public void ResetPassword(string passwordHash, DateTimeOffset now)
    {
        PasswordHash = passwordHash;
        FailedLoginCount = 0;
        LockedUntil = null;
        UpdatedAt = now;
    }

    private static void EnsureUsernameAllowed(string username)
    {
        if (!AllowedUsername().IsMatch(username))
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                "INVALID_USERNAME",
                "Tên đăng nhập phải có 4–30 ký tự, chỉ gồm chữ không dấu, số và dấu . _ -.");
        }
    }

    // "Không dấu" (M20): chữ cái tiếng Anh, số và . _ - để gõ được trên mọi bàn phím. Đã đổi sang chữ thường (T19)
    [GeneratedRegex("^[a-z0-9._-]{4,30}$")]
    private static partial Regex AllowedUsername();

    public long Id { get; private set; }

    public string Username { get; private set; } = null!;

    public string DisplayName { get; private set; } = null!;

    /// <summary>
    /// Không đọc ngược lại được mật khẩu; không bao giờ gửi ra API hay ghi log.
    /// Bỏ khi chuyển sang JSON: lỡ ghi cả User vào nhật ký thì mã băm không nằm lại trong bảng chỉ thêm.
    /// </summary>
    [JsonIgnore]
    public string PasswordHash { get; private set; } = null!;

    public UserRole Role { get; private set; }

    public UserStatus Status { get; private set; }

    /// <summary>Số lần sai liên tiếp; sai 5 lần thì khoá tạm 15 phút (mục 9.3).</summary>
    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
