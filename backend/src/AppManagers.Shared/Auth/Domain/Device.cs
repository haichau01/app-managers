namespace AppManagers.Shared.Auth.Domain;

/// <summary>Thiết bị, mục 9.3 bảng thiet_bi. Chỉ để nhận ra máy, không dùng thay đăng nhập.</summary>
public sealed class Device
{
    private Device()
    {
    }

    public long Id { get; private set; }

    /// <summary>Ví dụ A3; máy chủ cấp, không dùng lại.</summary>
    public string Code { get; private set; } = null!;

    /// <summary>App sinh và giữ trên máy, kể cả sau khi đăng xuất.</summary>
    public string InstallationId { get; private set; } = null!;

    public string? Name { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
