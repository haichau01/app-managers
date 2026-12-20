namespace AppManagers.Shared.Settings.Application;

/// <summary>Tên việc và bảng ghi nhật ký về thông tin tiệm (docs/design/glossary.md), một chỗ cho lệnh init và M20.</summary>
internal static class ShopSettingsAudit
{
    public const string ShopSettingsTable = "shop_settings";

    public const string CreateShopSettingsAction = "CREATE_SHOP_SETTINGS";
    public const string UpdateShopSettingsAction = "UPDATE_SHOP_SETTINGS";
}
