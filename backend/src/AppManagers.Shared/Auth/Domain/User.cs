using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Auth.Domain;

/// <summary>Người dùng, mục 9.3 bảng nguoi_dung.</summary>
public sealed partial class User
{
    // Mục 7, M20: tên đăng nhập 4–30 ký tự, không dấu; mật khẩu từ 8 ký tự
    public const int MinPasswordLength = 8;

    public const int MaxDisplayNameLength = 100;

    private User()
    {
    }

    /// <summary>Chủ tiệm đầu tiên, tạo bằng lệnh init (T2). Mật khẩu đã băm và đã kiểm tra bằng <see cref="EnsurePasswordAllowed"/>.</summary>
    public static User CreateOwner(string username, string displayName, string passwordHash, DateTimeOffset now)
    {
        EnsureUsernameAllowed(username);

        return new User
        {
            Username = username,
            DisplayName = NameRules.RequireName(displayName, MaxDisplayNameLength, "Tên người dùng"),
            PasswordHash = passwordHash,
            Role = UserRole.Owner,
            Status = UserStatus.Active,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>Kiểm tra trước khi băm, vì sau khi băm không biết mật khẩu dài bao nhiêu.</summary>
    public static void EnsurePasswordAllowed(string password)
    {
        if (password.Length < MinPasswordLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                "PASSWORD_TOO_SHORT",
                $"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự.");
        }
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

    // "Không dấu" (M20): chữ cái tiếng Anh, số và . _ - để gõ được trên mọi bàn phím
    [GeneratedRegex("^[A-Za-z0-9._-]{4,30}$")]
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
