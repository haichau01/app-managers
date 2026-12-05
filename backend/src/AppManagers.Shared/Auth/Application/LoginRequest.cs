namespace AppManagers.Shared.Auth.Application;

/// <param name="InstallationId">Mã cài đặt app giữ trên máy (mục 9.3, thiet_bi.ma_cai_dat).</param>
/// <param name="DeviceName">Mô tả máy, ví dụ "Android, Chrome"; chỉ để chủ tiệm nhận ra máy.</param>
public sealed record LoginRequest(string Username, string Password, string InstallationId, string? DeviceName);
