using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>reset-test-data</c> (mục 4.7 bước 5, 16.6): admin xoá dữ liệu thử một lần trước khi bán thật.
/// Chạy bằng tài khoản chủ cơ sở dữ liệu như lệnh migrate. Hỏi xác nhận bằng một câu gõ tay để không chạy nhầm.
/// </summary>
internal static class ResetTestDataCommand
{
    public const string Name = "reset-test-data";

    // Không dấu để gõ được trên mọi bàn phím
    private const string ConfirmationPhrase = "xoa du lieu thu";

    public static async Task RunAsync(IServiceProvider services)
    {
        ConsolePrompt.UseUtf8();

        Console.WriteLine("Lệnh này XOÁ HẲN mọi đơn hàng, thanh toán, giao dịch quỹ, phiếu thu nợ, phiếu kho, biến động kho và đơn chờ xử lý;");
        Console.WriteLine("đưa số dư quỹ, tồn và giá vốn hàng theo dõi kho về 0; mã đơn, hoá đơn, phiếu bắt đầu lại từ số 1.");
        Console.WriteLine("Giữ thư mục, sản phẩm, khách hàng, người dùng, thiết bị, hình thức, tài khoản và nhật ký.");
        Console.WriteLine("Chỉ chạy khi chưa bán thật, đã sao lưu, mọi máy đã đồng bộ hết và đăng xuất.");
        var answer = ConsolePrompt.Ask($"Gõ \"{ConfirmationPhrase}\" để tiếp tục: ");
        if (answer.Trim() != ConfirmationPhrase)
        {
            Console.Error.WriteLine("Không xoá gì.");
            Environment.ExitCode = 1;
            return;
        }

        await using var scope = services.CreateAsyncScope();
        IReadOnlyDictionary<string, long> erasedRows;
        try
        {
            erasedRows = await scope.ServiceProvider.GetRequiredService<TestDataReset>().ResetAsync(CancellationToken.None);
        }
        catch (BusinessRuleException exception)
        {
            Console.Error.WriteLine($"Chưa xoá: {exception.Message}");
            Environment.ExitCode = 1;
            return;
        }

        Console.WriteLine("Đã xoá dữ liệu thử. Số dòng đã xoá:");
        foreach (var (table, count) in erasedRows)
        {
            Console.WriteLine($"  {table}: {count}");
        }

        Console.WriteLine("Tiếp theo (mục 4.7 bước 6): đếm tiền và hàng, nhập tồn ban đầu, số dư ban đầu và ngày bắt đầu thật của từng quỹ.");
    }
}
