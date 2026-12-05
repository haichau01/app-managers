using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;

namespace AppManagers.Shared.Settings.Application;

/// <summary>Xem và sửa thông tin tiệm (F37, M20). Tên tiệm cũng hiện ở M01 trước khi đăng nhập.</summary>
public sealed class ShopSettingsService(
    IUnitOfWork unitOfWork,
    IShopSettingsRepository shopSettings,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    // Tên việc ghi nhật ký (.claude/glossary.md)
    private const string UpdateShopSettingsAction = "UPDATE_SHOP_SETTINGS";
    private const string ShopSettingsTable = "shop_settings";

    public Task<ShopSettingsView?> GetAsync(CancellationToken cancellationToken) => shopSettings.FindViewAsync(cancellationToken);

    public Task UpdateAsync(UpdateShopSettingsRequest request, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Người dùng đăng nhập được thì lệnh init đã tạo thông tin tiệm
                var shop = await shopSettings.FindForUpdateAsync(transactionToken)
                    ?? throw new InvalidOperationException("Chưa có thông tin tiệm; lệnh init chưa chạy.");

                var (oldName, oldAddress, oldPhone) = (shop.Name, shop.Address, shop.Phone);
                shop.Update(request.Name, request.Address, request.Phone, timeProvider.GetUtcNow());

                var changes = new AuditChanges()
                    .Compare("name", oldName, shop.Name)
                    .Compare("address", oldAddress, shop.Address)
                    .Compare("phone", oldPhone, shop.Phone);
                if (!changes.IsEmpty)
                {
                    auditLogger.Log(UpdateShopSettingsAction, ShopSettingsTable, shop.Id, changes.OldValues, changes.NewValues);
                }
            },
            cancellationToken);
}
