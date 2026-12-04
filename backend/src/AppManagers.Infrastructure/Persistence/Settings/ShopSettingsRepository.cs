using AppManagers.Shared.Settings.Application;
using AppManagers.Shared.Settings.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Settings;

internal sealed class ShopSettingsRepository(AppDbContext dbContext) : IShopSettingsRepository
{
    public Task<bool> ExistsAsync(CancellationToken cancellationToken) => dbContext.Set<ShopSettings>().AnyAsync(cancellationToken);

    public void Add(ShopSettings shopSettings) => dbContext.Set<ShopSettings>().Add(shopSettings);
}
