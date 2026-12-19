using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace AppManagers.IntegrationTests.Backup;

/// <summary>Mở file sao lưu như người dùng mở bằng tay: giải mã bằng gpg, giải nén, đọc từng bảng.</summary>
internal sealed record BackupFile(JsonElement Header, IReadOnlyDictionary<string, IReadOnlyList<string>> Tables, JsonElement Footer)
{
    // Máy lập trình Windows dùng gpg đi kèm Git; trong image và máy khác thì có sẵn trong PATH
    private const string GitForWindowsGpg = @"C:\Program Files\Git\usr\bin\gpg.exe";

    public static string GpgPath { get; } = File.Exists(GitForWindowsGpg) ? GitForWindowsGpg : "gpg";

    /// <summary>Tên bảng kèm phần, ví dụ car-wash|"public"."orders".</summary>
    public IReadOnlyList<string> Rows(string module, string table) => Tables[$"{module}|{table}"];

    public static async Task<BackupFile> OpenAsync(byte[] file, string password)
    {
        var (exitCode, content) = await DecryptAsync(file, password);
        Assert.Equal(0, exitCode);

        await using var gzip = new GZipStream(new MemoryStream(content), CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);
        var lines = (await reader.ReadToEndAsync(TestContext.Current.CancellationToken)).Split('\n', StringSplitOptions.RemoveEmptyEntries);

        var tables = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var position = 1;
        while (position < lines.Length - 1)
        {
            var table = Parse(lines[position]);
            var end = Array.IndexOf(lines, "\\.", position);
            tables.Add($"{table.GetProperty("module").GetString()}|{table.GetProperty("table").GetString()}", lines[(position + 1)..end]);
            position = end + 1;
        }

        return new BackupFile(Parse(lines[0]), tables, Parse(lines[^1]));
    }

    public static async Task<(int ExitCode, byte[] Content)> DecryptAsync(byte[] file, string password)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var home = Directory.CreateTempSubdirectory("app-managers-test-gpg-");
        try
        {
            string[] arguments =
                ["--batch", "--no-options", "--no-autostart", "--homedir", home.FullName, "--pinentry-mode", "loopback", "--passphrase-fd", "0", "--decrypt"];
            using var gpg = Process.Start(new ProcessStartInfo(GpgPath, arguments)
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            })!;
            using var content = new MemoryStream();
            var receiving = gpg.StandardOutput.BaseStream.CopyToAsync(content, cancellationToken);
            var errors = gpg.StandardError.ReadToEndAsync(cancellationToken);
            try
            {
                await gpg.StandardInput.BaseStream.WriteAsync(Encoding.UTF8.GetBytes(password + "\n"), cancellationToken);
                await gpg.StandardInput.BaseStream.WriteAsync(file, cancellationToken);
                gpg.StandardInput.Close();
            }
            catch (IOException)
            {
                // Sai mật khẩu thì gpg thoát trước khi đọc hết file; mã thoát cho biết kết quả
            }

            await receiving;
            await errors;
            await gpg.WaitForExitAsync(cancellationToken);
            return (gpg.ExitCode, content.ToArray());
        }
        finally
        {
            home.Delete(recursive: true);
        }
    }

    private static JsonElement Parse(string line) => JsonSerializer.Deserialize<JsonElement>(line);
}
