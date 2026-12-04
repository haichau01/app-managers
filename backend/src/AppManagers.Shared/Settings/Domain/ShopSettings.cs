using AppManagers.Shared.Common;

namespace AppManagers.Shared.Settings.Domain;

/// <summary>Thông tin tiệm, mục 9.3 bảng cai_dat_tiem. Chỉ có một dòng.</summary>
public sealed class ShopSettings
{
    public const int MaxNameLength = 100;

    private ShopSettings()
    {
    }

    /// <summary>Thông tin tiệm tạo bằng lệnh init; địa chỉ, số điện thoại chủ tiệm thêm sau ở M20.</summary>
    public static ShopSettings Create(string name, DateTimeOffset now) => new()
    {
        Name = NameRules.RequireName(name, MaxNameLength, "Tên tiệm"),
        CreatedAt = now,
        UpdatedAt = now,
    };

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Address { get; private set; }

    public string? Phone { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
