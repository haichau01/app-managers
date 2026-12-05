namespace AppManagers.Shared.Settings.Application;

/// <summary>Thông tin tiệm cho M20 (mục 9.3, cai_dat_tiem).</summary>
public sealed record ShopSettingsView(string Name, string? Address, string? Phone);
