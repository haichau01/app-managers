using System.Text;
using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>init</c> (T2): hỏi tên tiệm và chủ tiệm đầu tiên, rồi tạo cùng dữ liệu ban đầu mục 9.5. Chỉ chạy trên cơ sở dữ liệu mới.
/// Mật khẩu gõ khi chạy lệnh, không hiện chữ, không nằm trong tham số dòng lệnh hay file (người dùng chọn 05/12/2026).
/// </summary>
internal static class InitCommand
{
    public const string Name = "init";

    public static async Task RunAsync(IServiceProvider services)
    {
        // Gõ và hiện được tiếng Việt cả trên Windows
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        var request = AskForShopAndOwner();
        if (request is null)
        {
            Environment.ExitCode = 1;
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var initializer = scope.ServiceProvider.GetRequiredService<ShopInitializer>();
        try
        {
            await initializer.InitializeAsync(request, CancellationToken.None);
        }
        catch (BusinessRuleException exception)
        {
            // Lỗi người nhập sửa được (tên sai, đã khởi tạo): báo rõ, không in chi tiết kỹ thuật
            Console.Error.WriteLine($"Chưa khởi tạo: {exception.Message}");
            Environment.ExitCode = 1;
            return;
        }

        Console.WriteLine($"Đã khởi tạo tiệm. Chủ tiệm đăng nhập bằng tên \"{request.OwnerUsername}\".");
        Console.WriteLine("Giá sản phẩm mẫu suy ra từ ảnh, chủ tiệm kiểm tra lại trước khi bán thật (mục 9.5).");
    }

    private static InitializeShopRequest? AskForShopAndOwner()
    {
        var shopName = Ask("Tên tiệm: ");
        var username = Ask("Tên đăng nhập của chủ tiệm (4–30 ký tự, không dấu): ");
        var displayName = Ask("Tên hiển thị của chủ tiệm: ");
        var password = AskHidden("Mật khẩu (ít nhất 8 ký tự): ");
        if (password != AskHidden("Nhập lại mật khẩu: "))
        {
            Console.Error.WriteLine("Hai lần nhập mật khẩu không giống nhau. Chạy lại lệnh init.");
            return null;
        }

        return new InitializeShopRequest(shopName, username, displayName, password);
    }

    private static string Ask(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? string.Empty;
    }

    private static string AskHidden(string prompt)
    {
        Console.Write(prompt);

        // Nhập từ file hoặc ống dẫn thì không có bàn phím để ẩn chữ.
        // Chạy nhầm docker compose run -T trên terminal cũng rơi vào đây, và terminal sẽ hiện mật khẩu
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("(Không ẩn được chữ: mật khẩu có thể hiện trên màn hình. Chạy lệnh không có -T để ẩn.)");
            return Console.ReadLine() ?? string.Empty;
        }

        var password = new StringBuilder();
        for (var key = Console.ReadKey(intercept: true); key.Key != ConsoleKey.Enter; key = Console.ReadKey(intercept: true))
        {
            if (key.Key == ConsoleKey.Backspace)
            {
                password.Length = Math.Max(0, password.Length - 1);
                continue;
            }

            // Mũi tên, F1, Esc, Tab cho ký tự điều khiển; chủ tiệm không gõ lại được trên điện thoại nên bỏ qua
            if (char.IsControl(key.KeyChar))
            {
                continue;
            }

            password.Append(key.KeyChar);
        }

        Console.WriteLine();
        return password.ToString();
    }
}
