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

    // Mục 9.3 (1.15): ho_dem không bắt buộc, ten_rieng bắt buộc, mỗi trường tối đa 50 ký tự
    public const int MaxLastNameLength = 50;

    public const int MaxFirstNameLength = 50;

    // M01: sai 5 lần liên tiếp thì khoá 15 phút
    public const int MaxFailedLogins = 5;

    /// <summary>Thay mật khẩu của tài khoản đã xoá hẳn: không mật khẩu nào băm ra chuỗi này.</summary>
    public const string PurgedPasswordHash = "purged";

    /// <summary>Thời gian khôi phục được tài khoản đã xoá (F54).</summary>
    public static readonly TimeSpan TrashRetention = TimeSpan.FromDays(30);

    public const int TemporaryLockMinutes = 15;

    public static readonly TimeSpan TemporaryLockDuration = TimeSpan.FromMinutes(TemporaryLockMinutes);

    private User()
    {
    }

    /// <summary>Chủ tiệm đầu tiên, tạo bằng lệnh init (T2). Mật khẩu đã băm và đã kiểm tra bằng <see cref="EnsurePasswordAllowed"/>.</summary>
    public static User CreateOwner(string username, string? lastName, string firstName, string passwordHash, DateTimeOffset now) =>
        Create(username, lastName, firstName, passwordHash, UserRole.Owner, now);

    /// <summary>Chủ tiệm thêm người dùng ở M20. Mật khẩu đã băm và đã kiểm tra bằng <see cref="EnsurePasswordAllowed"/>.</summary>
    public static User Create(string username, string? lastName, string firstName, string passwordHash, UserRole role, DateTimeOffset now)
    {
        var normalizedUsername = NormalizeUsername(username);
        EnsureUsernameAllowed(normalizedUsername);

        return new User
        {
            Username = normalizedUsername,
            LastName = CheckLastName(lastName),
            FirstName = CheckFirstName(firstName),
            PasswordHash = passwordHash,
            Role = role,
            Status = UserStatus.Active,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public const string InvalidUsernameCode = "INVALID_USERNAME";
    public const string PasswordTooShortCode = "PASSWORD_TOO_SHORT";
    public const string PasswordTooLongCode = "PASSWORD_TOO_LONG";

    /// <summary>T19: tên đăng nhập không phân biệt hoa thường; lưu và tìm bằng chữ thường.</summary>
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

    public bool IsTemporarilyLocked(DateTimeOffset now) => CurrentFailedLogins.IsLocked(now);

    /// <summary>Bị khoá hoặc đã xoá (F54): không đăng nhập được, mọi phiên đã kết thúc.</summary>
    public bool IsLockedByOwner => Status == UserStatus.Locked || DeletedAt is not null;

    /// <summary>Lần thứ <see cref="MaxFailedLogins"/> liên tiếp thì khoá tạm (M01).</summary>
    public void RecordFailedLogin(DateTimeOffset now)
    {
        (FailedLoginCount, LockedUntil) = CurrentFailedLogins.AfterFailure(now);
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

    /// <summary>Sửa người dùng ở M20 (T28): chỉ họ tên và vai trò, tên đăng nhập không đổi.</summary>
    public void Update(string? lastName, string firstName, UserRole role, DateTimeOffset now)
    {
        // Kiểm tra hết rồi mới gán, để dữ liệu sai không đổi được một nửa
        var checkedLastName = CheckLastName(lastName);
        var checkedFirstName = CheckFirstName(firstName);

        LastName = checkedLastName;
        FirstName = checkedFirstName;
        Role = role;
        UpdatedAt = now;
    }

    /// <summary>Chủ tiệm khoá (F37). Kết thúc phiên do use case làm, cùng transaction.</summary>
    public void Lock(DateTimeOffset now)
    {
        Status = UserStatus.Locked;
        UpdatedAt = now;
    }

    /// <summary>Mở khoá không xoá số lần sai mật khẩu: khoá tạm vì sai 5 lần là việc khác (M01).</summary>
    public void MoveToTrash(long deletedById, DateTimeOffset now)
    {
        DeletedById = deletedById;
        DeletedAt = now;
        UpdatedAt = now;
    }

    public void RestoreFromTrash(DateTimeOffset now)
    {
        DeletedById = null;
        DeletedAt = null;
        UpdatedAt = now;
    }

    public void Unlock(DateTimeOffset now)
    {
        Status = UserStatus.Active;
        UpdatedAt = now;
    }

    /// <summary>Còn vào được Cài đặt: tiệm phải luôn có ít nhất một người như vậy (M20).</summary>
    public bool IsActiveOwner => Role == UserRole.Owner && Status == UserStatus.Active && DeletedAt is null;

    private static string? CheckLastName(string? lastName) => NameRules.OptionalName(lastName, MaxLastNameLength, "Họ và tên đệm");

    private static string CheckFirstName(string firstName) => NameRules.RequireName(firstName, MaxFirstNameLength, "Tên");

    private static void EnsureUsernameAllowed(string username)
    {
        if (!AllowedUsername().IsMatch(username))
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidUsernameCode,
                "Tên đăng nhập phải có 4–30 ký tự, chỉ gồm chữ không dấu, số và dấu . _ -.");
        }
    }

    // "Không dấu" (M20): chữ cái tiếng Anh, số và . _ - để gõ được trên mọi bàn phím. Đã đổi sang chữ thường (T19)
    [GeneratedRegex("^[a-z0-9._-]{4,30}$")]
    private static partial Regex AllowedUsername();

    public long Id { get; private set; }

    public string Username { get; private set; } = null!;

    /// <summary>Họ và tên đệm, ví dụ "Nguyễn Văn"; null khi không nhập (mục 9.3, ho_dem).</summary>
    public string? LastName { get; private set; }

    /// <summary>Tên, ví dụ "Lan"; hiện ở nút tài khoản (mục 3.2, ten_rieng).</summary>
    public string FirstName { get; private set; } = null!;

    /// <summary>Họ tên đầy đủ, hiện ở mọi chỗ ghi người (mục 3.2). Không lưu, để không lệch với hai trường trên.</summary>
    public string FullName => ComposeFullName(LastName, FirstName);

    /// <summary>
    /// Chỗ duy nhất ghép họ tên (mục 9.3): họ và tên đệm, dấu cách, tên. Truy vấn chỉ lấy hai cột cũng dùng hàm này.
    /// </summary>
    public static string ComposeFullName(string? lastName, string firstName) =>
        lastName is null ? firstName : $"{lastName} {firstName}";

    /// <summary>
    /// Không đọc ngược lại được mật khẩu; không bao giờ gửi ra API hay ghi log.
    /// Bỏ khi chuyển sang JSON: lỡ ghi cả User vào nhật ký thì mã băm không nằm lại trong bảng chỉ thêm.
    /// </summary>
    [JsonIgnore]
    public string PasswordHash { get; private set; } = null!;

    public UserRole Role { get; private set; }

    public UserStatus Status { get; private set; }

    /// <summary>Số lần sai liên tiếp; sai 5 lần thì khoá tạm 15 phút (mục 9.3).</summary>
    private FailedLogins CurrentFailedLogins => new(FailedLoginCount, LockedUntil);

    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Lúc vào Thùng rác (F54); trống là chưa xoá. Trạng thái khoá giữ nguyên để khôi phục đúng như cũ.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public long? DeletedById { get; private set; }
}
