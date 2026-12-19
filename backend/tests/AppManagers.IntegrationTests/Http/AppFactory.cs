using AppManagers.IntegrationTests.Backup;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Chạy app trong bộ nhớ với một thư mục wwwroot giả, chứa trang React và một file có mã băm.
/// </summary>
public sealed class AppFactory : WebApplicationFactory<Program>
{
    public const string IndexHtmlContent = "<!doctype html><title>app-managers test</title>";
    public const string HashedAssetPath = "/assets/index-a1b2c3.js";

    // Test HTTP chưa đọc ghi dữ liệu. App vẫn đòi chuỗi kết nối để khởi động, nên trỏ tới cổng 1
    // của chính máy: không có gì ở đó, test nào lỡ dùng cơ sở dữ liệu sẽ lỗi ngay, không chạm DB thật
    private const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=unused;Username=unused";

    private readonly string _webRoot = Directory.CreateTempSubdirectory("app-managers-wwwroot-").FullName;

    public AppFactory()
    {
        WriteWebRootFile("/index.html", IndexHtmlContent);
        WriteWebRootFile(HashedAssetPath, "console.log('test')");
    }

    private void WriteWebRootFile(string urlPath, string content)
    {
        var filePath = Path.Combine(_webRoot, urlPath.TrimStart('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, content);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseWebRoot(_webRoot)
            .UseSetting("ConnectionStrings:App", UnreachableDatabase)
            .UseSetting("Backup:GpgPath", BackupFile.GpgPath);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        Directory.Delete(_webRoot, recursive: true);
        GC.SuppressFinalize(this);
    }
}
