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
        builder.UseWebRoot(_webRoot);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        Directory.Delete(_webRoot, recursive: true);
        GC.SuppressFinalize(this);
    }
}
