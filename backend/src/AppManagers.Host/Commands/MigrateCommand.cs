using AppManagers.Host.Database;
using AppManagers.Infrastructure.Persistence;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>migrate</c>: chạy migration rồi thoát, không mở app (mục 10 thiết kế source base).
/// Bộ thật: chạy ngoài giờ bán và sao lưu trước.
/// </summary>
internal static class MigrateCommand
{
    public const string Name = "migrate";

    /// <param name="addDatabase">Cách nối cơ sở dữ liệu và các module của Program.cs, để hai nơi không lệch nhau.</param>
    public static async Task RunAsync(
        IConfiguration configuration,
        string appConnectionString,
        Func<IServiceCollection, string, IServiceCollection> addDatabase)
    {
        await using var serviceProvider = addDatabase(new ServiceCollection(), OwnerConnectionString.Require(configuration)).BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await DatabaseMigrator.MigrateAsync(context, appConnectionString, CancellationToken.None);
        Console.WriteLine("Đã chạy migration và cấp quyền cho tài khoản của app.");
    }
}
