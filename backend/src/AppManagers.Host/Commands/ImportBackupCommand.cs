using System.Globalization;
using AppManagers.Shared.Backup;
using AppManagers.Shared.Common;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>import-backup all|car-wash|rental đường-dẫn-file</c> (mục 4.11, 16.6): nạp bản sao lưu vào máy chủ mới, còn trống.
/// Chạy sau migrate, trước khi tạo người dùng nào. Dùng tài khoản ít quyền của app (mục 16.5).
/// </summary>
internal static class ImportBackupCommand
{
    public const string Name = "import-backup";

    public static async Task RunAsync(IServiceProvider services, string? moduleName, string? filePath)
    {
        ConsolePrompt.UseUtf8();
        if (string.IsNullOrWhiteSpace(filePath))
        {
            Fail("ghi đủ phần cần nạp và đường dẫn file, ví dụ: import-backup all /backup/ca-hai-2026-12-20.gpg");
            return;
        }

        try
        {
            await using var file = File.OpenRead(filePath);
            var password = ConsolePrompt.AskPassword("Mật khẩu file sao lưu: ");
            Console.WriteLine("Đang nạp, chờ tới khi có kết quả. Dừng giữa chừng thì dữ liệu như trước khi nạp.");

            await using var scope = services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<BackupImportService>();
            Show(await service.ImportIntoEmptyAsync(moduleName, file, password, CancellationToken.None));
        }
        catch (BusinessRuleException exception)
        {
            Fail(exception.Message);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Fail($"không đọc được file \"{filePath}\". {exception.Message}");
        }
    }

    private static void Show(BackupImportResult result)
    {
        var createdAt = VietnamClock.LocalTimeOf(result.Backup.CreatedAt).ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture);
        Console.WriteLine($"Đã nạp xong. Tiệm: {result.Backup.ShopName}. File tạo lúc {createdAt}.");
        foreach (var module in result.Modules)
        {
            Console.WriteLine($"  {module.Module}: thêm {module.AddedRows} bản ghi, cập nhật {module.UpdatedRows}");
        }

        Console.WriteLine("Người dùng và mật khẩu theo file. Còn phần khác cần nạp thì nạp trước khi tạo thêm người dùng.");
    }

    private static void Fail(string reason)
    {
        Console.Error.WriteLine($"Chưa nạp: {reason}");
        Environment.ExitCode = 1;
    }
}
