using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>create-super-admin</c> (mục 2.1, 16.6): hỏi tên đăng nhập, họ tên, mật khẩu rồi tạo tài khoản cấp cao nhất.
/// Đã có thì từ chối; nhật ký ghi nguồn ADMIN (T3).
/// </summary>
internal static class CreateSuperAdminCommand
{
    public const string Name = "create-super-admin";

    public static async Task RunAsync(IServiceProvider services)
    {
        ConsolePrompt.UseUtf8();

        var request = AskForSuperAdmin();
        if (request is null)
        {
            Environment.ExitCode = 1;
            return;
        }

        await using var scope = services.CreateAsyncScope();
        try
        {
            await scope.ServiceProvider.GetRequiredService<SuperAdminCreator>().CreateAsync(request, CancellationToken.None);
        }
        catch (BusinessRuleException exception)
        {
            Console.Error.WriteLine($"Chưa tạo: {exception.Message}");
            Environment.ExitCode = 1;
            return;
        }

        Console.WriteLine($"Đã tạo tài khoản cấp cao nhất \"{User.NormalizeUsername(request.Username)}\".");
        Console.WriteLine("Không có người thứ hai mở hộ tài khoản này: quên mật khẩu thì dùng lệnh reset-password trên máy chủ.");
    }

    private static CreateSuperAdminRequest? AskForSuperAdmin()
    {
        var username = ConsolePrompt.Ask("Tên đăng nhập của cấp cao nhất (4–30 ký tự, không dấu): ");
        var lastName = ConsolePrompt.Ask("Họ và tên đệm (có thể bỏ trống): ");
        var firstName = ConsolePrompt.Ask("Tên: ");
        var password = ConsolePrompt.AskNewPassword($"Mật khẩu (ít nhất {User.MinPasswordLength} ký tự): ");
        if (password is null)
        {
            Console.Error.WriteLine("Hai lần nhập mật khẩu không giống nhau. Chạy lại lệnh create-super-admin.");
            return null;
        }

        return new CreateSuperAdminRequest(username, lastName, firstName, password);
    }
}
