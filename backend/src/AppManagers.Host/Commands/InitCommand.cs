using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>init</c> (T2): hỏi tên tiệm và chủ tiệm đầu tiên, rồi tạo cùng dữ liệu ban đầu mục 9.5. Chỉ chạy trên cơ sở dữ liệu mới.
/// </summary>
internal static class InitCommand
{
    public const string Name = "init";

    public static async Task RunAsync(IServiceProvider services)
    {
        ConsolePrompt.UseUtf8();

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

        Console.WriteLine($"Đã khởi tạo tiệm. Chủ tiệm đăng nhập bằng tên \"{User.NormalizeUsername(request.OwnerUsername)}\".");
        Console.WriteLine("Giá sản phẩm mẫu suy ra từ ảnh, chủ tiệm kiểm tra lại trước khi bán thật (mục 9.5).");
    }

    private static InitializeShopRequest? AskForShopAndOwner()
    {
        var shopName = ConsolePrompt.Ask("Tên tiệm: ");
        var username = ConsolePrompt.Ask("Tên đăng nhập của chủ tiệm (4–30 ký tự, không dấu): ");
        var lastName = ConsolePrompt.Ask("Họ và tên đệm của chủ tiệm (có thể bỏ trống): ");
        var firstName = ConsolePrompt.Ask("Tên của chủ tiệm: ");
        var password = ConsolePrompt.AskNewPassword($"Mật khẩu (ít nhất {User.MinPasswordLength} ký tự): ");
        if (password is null)
        {
            Console.Error.WriteLine("Hai lần nhập mật khẩu không giống nhau. Chạy lại lệnh init.");
            return null;
        }

        return new InitializeShopRequest(shopName, username, lastName, firstName, password);
    }
}
