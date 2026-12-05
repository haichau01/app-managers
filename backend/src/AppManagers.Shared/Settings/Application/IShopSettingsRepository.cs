using AppManagers.Shared.Settings.Domain;

namespace AppManagers.Shared.Settings.Application;

public interface IShopSettingsRepository
{
    Task<bool> ExistsAsync(CancellationToken cancellationToken);

    /// <summary>Chỉ đọc; null khi chưa chạy lệnh init.</summary>
    Task<ShopSettingsView?> FindViewAsync(CancellationToken cancellationToken);

    /// <summary>Khoá dòng đến hết transaction, để hai lần sửa cùng lúc ghi nhật ký đúng giá trị trước của nhau.</summary>
    Task<ShopSettings?> FindForUpdateAsync(CancellationToken cancellationToken);

    void Add(ShopSettings shopSettings);
}
