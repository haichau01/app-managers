namespace AppManagers.Shared.Settings.Domain;

/// <summary>Thông tin tiệm, mục 9.3 bảng cai_dat_tiem. Chỉ có một dòng.</summary>
public sealed class ShopSettings
{
    private ShopSettings()
    {
    }

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Address { get; private set; }

    public string? Phone { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
