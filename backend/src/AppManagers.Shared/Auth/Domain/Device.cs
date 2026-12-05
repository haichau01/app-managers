namespace AppManagers.Shared.Auth.Domain;

/// <summary>Thiết bị, mục 9.3 bảng thiet_bi. Chỉ để nhận ra máy, không dùng thay đăng nhập.</summary>
public sealed class Device
{
    public const string CodePrefix = "TB";

    public const int MaxNameLength = 100;

    private Device()
    {
    }

    /// <summary>Đăng nhập lần đầu trên máy: máy chủ cấp mã từ bộ đếm TB (mục 9.3).</summary>
    /// <param name="name">Mô tả máy app tự gửi, ví dụ "Android, Chrome"; dài quá thì cắt bớt vì chỉ để nhận ra máy.</param>
    public static Device Register(string code, string installationId, string? name, DateTimeOffset now) => new()
    {
        Code = code,
        InstallationId = installationId,
        Name = ShortenName(name),
        CreatedAt = now,
        UpdatedAt = now,
    };

    /// <summary>Mã cài đặt là UUID app sinh ra (mục 9.3, chuỗi 36 ký tự).</summary>
    public static bool IsValidInstallationId(string installationId) =>
        installationId.Length == 36 && Guid.TryParseExact(installationId, "D", out _);

    /// <summary>Cùng một UUID viết hoa hay thường vẫn là một máy: lưu, khoá và tìm bằng chữ thường.</summary>
    public static string NormalizeInstallationId(string installationId) => installationId.ToLowerInvariant();

    private static string? ShortenName(string? name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= MaxNameLength ? trimmed : trimmed[..MaxNameLength];
    }

    public long Id { get; private set; }

    /// <summary>Ví dụ TB000003; máy chủ cấp, không dùng lại.</summary>
    public string Code { get; private set; } = null!;

    /// <summary>App sinh và giữ trên máy, kể cả sau khi đăng xuất.</summary>
    public string InstallationId { get; private set; } = null!;

    public string? Name { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
