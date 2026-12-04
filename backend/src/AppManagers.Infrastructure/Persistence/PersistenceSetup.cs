using AppManagers.Shared.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AppManagers.Infrastructure.Persistence;

public static class PersistenceSetup
{
    public static IServiceCollection AddAppManagersPersistence(this IServiceCollection services, string connectionString)
    {
        // Không bật EnableRetryOnFailure: chỉ UnitOfWork chạy lại, và chỉ khi deadlock (mục 5 thiết kế source base)
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(WithoutKerberos(connectionString)));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IRowLocks, RowLocks>();
        services.AddScoped<ICodeGenerator, CodeGenerator>();
        return services;
    }

    // App đăng nhập PostgreSQL bằng mật khẩu, không dùng Kerberos. Để mặc định thì Npgsql thử nạp thư viện
    // Kerberos mà image ASP.NET không có, và ghi lỗi "libgssapi_krb5.so.2" mỗi lần kết nối
    private static string WithoutKerberos(string connectionString) =>
        new NpgsqlConnectionStringBuilder(connectionString) { GssEncryptionMode = GssEncryptionMode.Disable }.ToString();
}
