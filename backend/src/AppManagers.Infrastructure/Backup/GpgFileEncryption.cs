using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AppManagers.Shared.Backup;
using Microsoft.Extensions.Configuration;

namespace AppManagers.Infrastructure.Backup;

/// <summary>
/// Mã hoá bằng công cụ gpg có trong image (mục 16.5), nên file mở được cả khi không còn app: <c>gpg --decrypt</c>.
/// Nội dung đi qua đường ống, không ghi ra đĩa.
/// </summary>
internal sealed class GpgFileEncryption(IConfiguration configuration) : IFileEncryption
{
    private const string DefaultProgram = "gpg";
    private const int CopyBufferSize = 81_920;

    // Số vòng băm mật khẩu cao nhất của OpenPGP, để dò mật khẩu chậm nhất có thể
    private const string KeyStretchingCount = "65011712";

    private static readonly string[] EncryptArguments =
    [
        "--symmetric", "--cipher-algo", "AES256",
        "--s2k-mode", "3", "--s2k-digest-algo", "SHA512", "--s2k-count", KeyStretchingCount,
        // Nội dung đã nén bằng gzip
        "--compress-algo", "none",
    ];

    public async Task EncryptAsync(
        Func<Stream, CancellationToken, Task> writeContentAsync,
        string password,
        Stream destination,
        CancellationToken cancellationToken)
    {
        // gpg cần một thư mục riêng ghi được; không dùng thư mục nhà để không đụng khoá có sẵn trên máy
        var home = Directory.CreateTempSubdirectory("app-managers-gpg-");
        try
        {
            using var gpg = Start(home.FullName, EncryptArguments);
            await PipeAsync(gpg, writeContentAsync, password, destination, cancellationToken);
        }
        finally
        {
            home.Delete(recursive: true);
        }
    }

    public async Task<TResult> DecryptAsync<TResult>(
        Stream encrypted,
        string password,
        Func<Stream, CancellationToken, Task<TResult>> readContentAsync,
        CancellationToken cancellationToken)
    {
        var home = Directory.CreateTempSubdirectory("app-managers-gpg-");
        try
        {
            using var gpg = Start(home.FullName, ["--decrypt"]);
            return await PipeDecryptedAsync(gpg, encrypted, password, readContentAsync, cancellationToken);
        }
        finally
        {
            home.Delete(recursive: true);
        }
    }

    private Process Start(string home, string[] action)
    {
        var program = configuration["Backup:GpgPath"] is { Length: > 0 } path ? path : DefaultProgram;
        string[] arguments =
        [
            "--batch", "--quiet", "--no-options", "--no-autostart", "--homedir", home,
            // Mật khẩu là dòng đầu của đầu vào, không đặt trên dòng lệnh vì ai trên máy cũng xem được
            "--pinentry-mode", "loopback", "--passphrase-fd", "0",
            "--output", "-",
            .. action,
        ];
        var startInfo = new ProcessStartInfo(program, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        try
        {
            return Process.Start(startInfo) ?? throw new InvalidOperationException($"Không chạy được {program}.");
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"Không tìm thấy {program} để mã hoá, giải mã bản sao lưu; đặt Backup:GpgPath.", exception);
        }
    }

    private static async Task PipeAsync(
        Process gpg,
        Func<Stream, CancellationToken, Task> writeContentAsync,
        string password,
        Stream destination,
        CancellationToken cancellationToken)
    {
        // Một đầu hỏng thì dừng đầu kia: nếu không, đầu còn lại chờ mãi vì đường ống đầy
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var errors = gpg.StandardError.ReadToEndAsync(CancellationToken.None);
        var feeding = StopOnFailureAsync(() => FeedAsync(gpg, writeContentAsync, password, stopping.Token), gpg, stopping);
        var receiving = StopOnFailureAsync(
            () => gpg.StandardOutput.BaseStream.CopyToAsync(destination, stopping.Token), gpg, stopping);
        try
        {
            await Task.WhenAll(feeding, receiving);
        }
        finally
        {
            // Chờ gpg thoát hẳn rồi mới xoá thư mục của nó
            await gpg.WaitForExitAsync(CancellationToken.None);
        }

        if (gpg.ExitCode != 0)
        {
            throw new InvalidOperationException($"gpg không mã hoá được bản sao lưu: {(await errors).Trim()}");
        }
    }

    private static async Task<TResult> PipeDecryptedAsync<TResult>(
        Process gpg,
        Stream encrypted,
        string password,
        Func<Stream, CancellationToken, Task<TResult>> readContentAsync,
        CancellationToken cancellationToken)
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var errors = gpg.StandardError.ReadToEndAsync(CancellationToken.None);
        TResult? result = default;
        var feeding = StopOnFailureAsync(() => FeedUntilGpgStopsAsync(gpg, encrypted, password, stopping.Token), gpg, stopping);
        var reading = StopOnFailureAsync(
            async () => result = await readContentAsync(gpg.StandardOutput.BaseStream, stopping.Token), gpg, stopping);
        try
        {
            await Task.WhenAll(feeding, reading);
        }
        catch (InvalidDataException)
        {
            throw BackupImportErrors.FileUnreadable();
        }
        finally
        {
            await gpg.WaitForExitAsync(CancellationToken.None);
            await errors;
        }

        // gpg chỉ biết file bị sửa hay bị cắt khi đọc tới cuối, sau khi đã đưa nội dung ra
        return gpg.ExitCode == 0 ? result! : throw BackupImportErrors.FileUnreadable();
    }

    private static Task FeedUntilGpgStopsAsync(Process gpg, Stream encrypted, string password, CancellationToken cancellationToken) =>
        FeedAsync(gpg, (input, inputToken) => CopyUntilClosedAsync(encrypted, input, inputToken), password, cancellationToken);

    /// <summary>
    /// Sai mật khẩu thì gpg thoát trước khi nhận hết file: đọc bỏ phần còn lại, vì trình duyệt đang gửi dở mà bị cắt thì chỉ
    /// thấy "mất kết nối", không thấy lý do. Lỗi khi đọc file gửi lên (mất mạng) thì để ném ra, không nhầm với file hỏng.
    /// </summary>
    private static async Task CopyUntilClosedAsync(Stream encrypted, Stream input, CancellationToken cancellationToken)
    {
        var buffer = new byte[CopyBufferSize];
        var isClosed = false;
        int read;
        while ((read = await encrypted.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (isClosed)
            {
                continue;
            }

            try
            {
                await input.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
            catch (IOException)
            {
                isClosed = true;
            }
        }
    }

    private static async Task FeedAsync(
        Process gpg, Func<Stream, CancellationToken, Task> writeContentAsync, string password, CancellationToken cancellationToken)
    {
        // Đóng đầu vào là báo gpg đã hết nội dung; chỉ đóng khi ghi đủ, hỏng giữa chừng thì gpg bị dừng
        var input = gpg.StandardInput.BaseStream;
        await input.WriteAsync(Encoding.UTF8.GetBytes(password + "\n"), cancellationToken);
        await writeContentAsync(input, cancellationToken);
        await input.DisposeAsync();
    }

    private static async Task StopOnFailureAsync(Func<Task> work, Process gpg, CancellationTokenSource stopping)
    {
        try
        {
            await work();
        }
        catch
        {
            await stopping.CancelAsync();
            gpg.Kill();
            throw;
        }
    }
}
