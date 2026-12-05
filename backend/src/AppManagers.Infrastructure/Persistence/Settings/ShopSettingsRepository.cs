using AppManagers.Shared.Settings.Application;
using AppManagers.Shared.Settings.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Settings;

internal sealed class ShopSettingsRepository(AppDbContext dbContext) : IShopSettingsRepository
{
    public Task<bool> ExistsAsync(CancellationToken cancellationToken) => dbContext.Set<ShopSettings>().AnyAsync(cancellationToken);

    public Task<ShopSettingsView?> FindViewAsync(CancellationToken cancellationToken) =>
        dbContext.Set<ShopSettings>()
            .AsNoTracking()
            .Select(settings => new ShopSettingsView(settings.Name, settings.Address, settings.Phone))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<ShopSettings?> FindForUpdateAsync(CancellationToken cancellationToken)
    {
        // Khoá ngoài transaction thì mở ngay sau câu lệnh, không chặn được lần sửa song song
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khoá thông tin tiệm phải nằm trong RunInTransactionAsync.");
        }

        return dbContext.Set<ShopSettings>()
            .FromSql($"SELECT * FROM shop_settings FOR NO KEY UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
    }

    public void Add(ShopSettings shopSettings) => dbContext.Set<ShopSettings>().Add(shopSettings);
}
