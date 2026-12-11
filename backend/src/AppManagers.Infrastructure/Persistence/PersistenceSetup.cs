using AppManagers.Shared.Abstractions;
using Microsoft.EntityFrameworkCore;
using AppManagers.Infrastructure.Persistence.Auth;
using AppManagers.Infrastructure.Persistence.Records;
using AppManagers.Infrastructure.Persistence.Settings;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace AppManagers.Infrastructure.Persistence;

public static class PersistenceSetup
{
    public static IServiceCollection AddAppManagersPersistence(this IServiceCollection services, string connectionString)
    {
        // Không bật EnableRetryOnFailure: chỉ UnitOfWork chạy lại, và chỉ khi deadlock (mục 5 thiết kế source base)
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(WithoutKerberos(connectionString)));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton(new KnownConstraint("ux_users_username", UserErrors.UsernameTaken));
        services.AddSingleton(new KnownConstraint("ux_users_super_admin", SuperAdminCreator.SuperAdminExists));
        services.AddScoped<IRowLocks, RowLocks>();
        services.AddScoped<ICodeGenerator, CodeGenerator>();
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<IAuditLogQueries, AuditLogQueries>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IShopSettingsRepository, ShopSettingsRepository>();
        // Giờ máy chủ (mục 16.2); test thay bằng giờ cố định
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }

    // App đăng nhập PostgreSQL bằng mật khẩu, không dùng Kerberos. Để mặc định thì Npgsql thử nạp thư viện
    // Kerberos mà image ASP.NET không có, và ghi lỗi "libgssapi_krb5.so.2" mỗi lần kết nối
    private static string WithoutKerberos(string connectionString) =>
        new NpgsqlConnectionStringBuilder(connectionString) { GssEncryptionMode = GssEncryptionMode.Disable }.ToString();
}
