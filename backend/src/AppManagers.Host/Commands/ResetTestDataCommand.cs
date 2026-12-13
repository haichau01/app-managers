using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>reset-test-data car-wash</c> hoặc <c>reset-test-data rental</c> (mục 4.7 bước 5, 16.6): admin xoá dữ liệu thử trước khi bán thật.
/// Chạy bằng tài khoản chủ cơ sở dữ liệu như lệnh migrate. Lệnh ở bộ thử và bộ thật giống hệt nhau, nên in tên tiệm,
/// tên cơ sở dữ liệu, số dòng sẽ xoá và bắt gõ lại tên cơ sở dữ liệu để không xoá nhầm dữ liệu thật (T52).
/// </summary>
internal static class ResetTestDataCommand
{
    public const string Name = "reset-test-data";

    public static async Task RunAsync(IServiceProvider services, string? moduleName, string databaseName)
    {
        ConsolePrompt.UseUtf8();

        await using var scope = services.CreateAsyncScope();
        var reset = scope.ServiceProvider.GetRequiredService<TestDataReset>();
        try
        {
            var preview = await reset.PreviewAsync(moduleName, CancellationToken.None);
            if (!Confirm(preview, moduleName, databaseName))
            {
                Console.Error.WriteLine("Không xoá gì.");
                Environment.ExitCode = 1;
                return;
            }

            ShowErased(await reset.ResetAsync(moduleName, CancellationToken.None));
        }
        catch (BusinessRuleException exception)
        {
            Console.Error.WriteLine($"Chưa xoá: {exception.Message}");
            Environment.ExitCode = 1;
        }
    }

    private static bool Confirm(TestDataResetPreview preview, string? moduleName, string databaseName)
    {
        Console.WriteLine($"Tiệm: {preview.ShopName}");
        Console.WriteLine($"Cơ sở dữ liệu: {databaseName}");
        Console.WriteLine($"Phần bị xoá: {moduleName}. Phần còn lại giữ nguyên.");
        Console.WriteLine("Số dòng sẽ bị XOÁ HẲN:");
        WriteRows(preview.RowsToErase);
        Console.WriteLine("Số dư quỹ, tồn và giá vốn hàng theo dõi kho về 0; mã đơn, hoá đơn, phiếu bắt đầu lại từ số 1.");
        Console.WriteLine("Giữ danh mục, hàng hoá, khách hàng, người dùng, thiết bị, hình thức, tài khoản, nhà trọ, phòng và nhật ký.");
        Console.WriteLine("Chỉ chạy khi chưa bán thật, đã sao lưu, mọi máy đã đồng bộ hết và đăng xuất.");

        var answer = ConsolePrompt.Ask($"Gõ tên cơ sở dữ liệu \"{databaseName}\" để xoá: ");
        return databaseName.Length > 0 && answer.Trim() == databaseName;
    }

    private static void ShowErased(IReadOnlyDictionary<string, long> erasedRows)
    {
        Console.WriteLine("Đã xoá dữ liệu thử. Số dòng đã xoá:");
        WriteRows(erasedRows);
        Console.WriteLine("Tiếp theo (mục 4.7 bước 6): đếm tiền và hàng, nhập tồn ban đầu, số dư ban đầu và ngày bắt đầu thật của từng quỹ.");
    }

    private static void WriteRows(IReadOnlyDictionary<string, long> rows)
    {
        foreach (var (table, count) in rows)
        {
            Console.WriteLine($"  {table}: {count}");
        }
    }
}
