using AppManagers.Host.Auth;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Backup;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Host;

/// <summary>Use case của phần chung (đăng nhập, người dùng, cài đặt, nhật ký); module tự đăng ký use case của mình.</summary>
// public để test nối dịch vụ đúng như Program.cs
public static class SharedUseCasesSetup
{
    public static IServiceCollection AddSharedUseCases(this IServiceCollection services)
    {
        services.AddScoped<LoginService>();
        // Một bộ đếm cho cả app: tên không có thật cũng bị khoá tạm như tên có thật (T23)
        services.AddSingleton<UnknownUsernameAttempts>();
        services.AddScoped<SessionService>();
        services.AddScoped<PasswordService>();
        services.AddScoped<UserAdministrationService>();
        services.AddScoped<UserTrashService>();
        services.AddHostedService<UserTrashCleanupWorker>();
        services.AddScoped<IUserAccounts, UserAccounts>();
        services.AddScoped<ShopInitializer>();
        services.AddScoped<SuperAdminCreator>();
        services.AddScoped<TestDataReset>();
        services.AddScoped<ShopSettingsService>();
        services.AddScoped<AuditLogService>();
        services.AddSingleton<BackupSlot>();
        services.AddSingleton<BackupImportGate>();
        services.AddScoped<BackupDownloadService>();
        services.AddScoped<BackupImportService>();
        return services;
    }
}
