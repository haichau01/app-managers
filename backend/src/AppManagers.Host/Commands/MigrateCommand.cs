using AppManagers.Infrastructure.Persistence;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>migrate</c>: chạy migration rồi thoát, không mở app (mục 10 thiết kế source base).
/// Bộ thật: chạy ngoài giờ bán và sao lưu trước.
/// </summary>
internal static class MigrateCommand
{
    public const string Name = "migrate";

    public const string MigrationConnectionStringName = "Migration";

    private const string MissingMigrationConnectionStringMessage =
        "Lệnh migrate và reset-test-data cần chuỗi kết nối ConnectionStrings:Migration bằng tài khoản chủ cơ sở dữ liệu.";

    /// <param name="addDatabase">Cách nối cơ sở dữ liệu và các module của Program.cs, để hai nơi không lệch nhau.</param>
    public static async Task RunAsync(
        IConfiguration configuration,
        string appConnectionString,
        Func<IServiceCollection, string, IServiceCollection> addDatabase)
    {
        await using var serviceProvider = addDatabase(new ServiceCollection(), RequireOwnerConnectionString(configuration)).BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await DatabaseMigrator.MigrateAsync(context, appConnectionString, CancellationToken.None);
        Console.WriteLine("Đã chạy migration và cấp quyền cho tài khoản của app.");
    }

    /// <summary>Tài khoản chủ cơ sở dữ liệu, chỉ lệnh migrate và reset-test-data dùng; app chạy bằng tài khoản ít quyền.</summary>
    public static string RequireOwnerConnectionString(IConfiguration configuration)
    {
        var ownerConnectionString = configuration.GetConnectionString(MigrationConnectionStringName);
        if (string.IsNullOrWhiteSpace(ownerConnectionString))
        {
            throw new InvalidOperationException(MissingMigrationConnectionStringMessage);
        }

        return ownerConnectionString;
    }
}
