namespace AppManagers.Host.Security;

/// <summary>
/// Bộ thật phải ghi đúng địa chỉ của tiệm ở <c>AllowedHosts</c>. Để <c>*</c> thì app nhận mọi tên máy
/// trong header Host, nên dừng ngay lúc khởi động thay vì chạy với cấu hình thử (mục 16.3).
/// </summary>
internal static class AllowedHostsGuard
{
    private const string SettingName = "AllowedHosts";
    private const string AnyHost = "*";

    private const string NotRestrictedMessage =
        $"{SettingName} phải ghi đúng địa chỉ của máy chủ, ví dụ \"192.168.1.10\", không được để trống hay \"{AnyHost}\".";

    public static void EnsureRestricted(IConfiguration configuration, IHostEnvironment environment)
    {
        // Lúc lập trình chạy bằng localhost với cổng Vite, không cần giới hạn
        if (environment.IsDevelopment())
        {
            return;
        }

        var hosts = (configuration[SettingName] ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (hosts.Length == 0 || hosts.Contains(AnyHost))
        {
            throw new InvalidOperationException(NotRestrictedMessage);
        }
    }
}
