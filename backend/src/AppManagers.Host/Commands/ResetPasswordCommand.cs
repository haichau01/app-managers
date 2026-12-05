using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;

namespace AppManagers.Host.Commands;

/// <summary>
/// Lệnh <c>reset-password</c> (mục 16.6): admin đặt lại mật khẩu cho chủ tiệm quên mật khẩu, sau khi đã xác minh đúng người.
/// Mở khoá tạm và kết thúc mọi phiên của người đó; nhật ký ghi nguồn ADMIN (T3).
/// </summary>
internal static class ResetPasswordCommand
{
    public const string Name = "reset-password";

    public static async Task RunAsync(IServiceProvider services)
    {
        ConsolePrompt.UseUtf8();

        var username = ConsolePrompt.Ask("Tên đăng nhập cần đặt lại mật khẩu: ");
        var password = ConsolePrompt.AskNewPassword($"Mật khẩu mới (ít nhất {User.MinPasswordLength} ký tự): ");
        if (password is null)
        {
            Console.Error.WriteLine("Hai lần nhập mật khẩu không giống nhau. Chạy lại lệnh reset-password.");
            Environment.ExitCode = 1;
            return;
        }

        await using var scope = services.CreateAsyncScope();
        try
        {
            await scope.ServiceProvider.GetRequiredService<PasswordService>().ResetPasswordAsync(username, password, CancellationToken.None);
        }
        catch (BusinessRuleException exception)
        {
            Console.Error.WriteLine($"Chưa đặt lại: {exception.Message}");
            Environment.ExitCode = 1;
            return;
        }

        Console.WriteLine($"Đã đặt lại mật khẩu cho \"{User.NormalizeUsername(username)}\". Mọi máy của người này phải đăng nhập lại.");
    }
}
