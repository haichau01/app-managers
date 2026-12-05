namespace AppManagers.Shared.Settings.Application;

public sealed record UpdateShopSettingsRequest(string Name, string? Address, string? Phone);
