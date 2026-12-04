using AppManagers.Shared.Settings.Domain;

namespace AppManagers.Shared.Settings.Application;

public interface IShopSettingsRepository
{
    Task<bool> ExistsAsync(CancellationToken cancellationToken);

    void Add(ShopSettings shopSettings);
}
