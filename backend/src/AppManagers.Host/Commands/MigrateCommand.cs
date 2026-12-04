using AppManagers.Host.Database;
using AppManagers.Infrastructure.Persistence;
using CarWash.Infrastructure;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>migrate</c>: chạy migration rồi thoát, không mở app (mục 10 thiết kế source base).
/// Bộ thật: chạy ngoài giờ bán và sao lưu trước.
/// </summary>
internal static class MigrateCommand
{
    public const string Name = "migrate";

    public const string MigrationConnectionStringName = "Migration";

    public static async Task RunAsync(IConfiguration configuration, string appConnectionString)
    {
        // Tài khoản chủ cơ sở dữ liệu, chỉ lệnh này dùng; app chạy bằng tài khoản ít quyền
        var ownerConnectionString = configuration.GetConnectionString(MigrationConnectionStringName);
        if (string.IsNullOrWhiteSpace(ownerConnectionString))
        {
            throw new InvalidOperationException(AppConnectionString.MissingMigrationMessage);
        }

        // Cùng cách nối như Program.cs, nhưng bằng tài khoản chủ
        var services = new ServiceCollection()
            .AddAppManagersPersistence(ownerConnectionString)
            .AddCarWashInfrastructure();
        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await DatabaseMigrator.MigrateAsync(context, appConnectionString, CancellationToken.None);
        Console.WriteLine("Đã chạy migration và cấp quyền cho tài khoản của app.");
    }
}
