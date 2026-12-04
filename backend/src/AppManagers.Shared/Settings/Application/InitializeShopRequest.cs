namespace AppManagers.Shared.Settings.Application;

public sealed record InitializeShopRequest(string ShopName, string OwnerUsername, string OwnerDisplayName, string OwnerPassword);
