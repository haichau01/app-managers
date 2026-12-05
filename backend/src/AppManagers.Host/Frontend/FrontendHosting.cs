using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Net.Http.Headers;

namespace AppManagers.Host.Frontend;

/// <summary>
/// Phục vụ file React đã build trong wwwroot, để cả app chỉ có một địa chỉ, không cần CORS (mục 16.1).
/// Đường dẫn /api không có endpoint thì vẫn trả 404 JSON, không trả trang React.
/// </summary>
internal static class FrontendHosting
{
    private const string IndexFile = "index.html";

    // "nonfile": đường dẫn có đuôi file (như .js) để middleware file tĩnh trả, không trả trang React.
    // Không thêm endpoint dự phòng riêng cho /api: endpoint đó nhận mọi phương thức,
    // nên gửi sai phương thức tới API có thật sẽ ra 404 thay vì 405.
    private const string PageRoutePattern = $"{{**path:nonfile:{NotApiRouteConstraint.Name}}}";

    // Vite đặt mã băm vào tên file trong thư mục này, nên nội dung một file không bao giờ đổi
    private const string HashedAssetsPath = "/assets";
    private const string CacheForever = "public, max-age=31536000, immutable";

    // index.html phải hỏi lại máy chủ mỗi lần, để điện thoại nhận bản app mới sau khi cập nhật
    private const string AlwaysRevalidate = "no-cache";

    public static IServiceCollection AddFrontendHosting(this IServiceCollection services) =>
        services.Configure<RouteOptions>(options =>
            options.SetParameterPolicy<NotApiRouteConstraint>(NotApiRouteConstraint.Name));

    public static WebApplication UseFrontendFiles(this WebApplication app)
    {
        app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = SetCacheHeader });
        return app;
    }

    /// <summary>
    /// Mọi đường dẫn trang trả index.html, để React tự chọn màn hình. Mở cho người chưa đăng nhập, vì React phải tải được
    /// để hiện màn đăng nhập; dữ liệu nằm sau API, API mới kiểm tra quyền.
    /// </summary>
    public static WebApplication MapFrontendFallback(this WebApplication app)
    {
        app.MapFallbackToFile(
                PageRoutePattern,
                IndexFile,
                new StaticFileOptions { OnPrepareResponse = SetCacheHeader })
            .AllowAnonymous();
        return app;
    }

    private static void SetCacheHeader(StaticFileResponseContext context)
    {
        var isHashedAsset = context.Context.Request.Path.StartsWithSegments(HashedAssetsPath);
        context.Context.Response.Headers[HeaderNames.CacheControl] = isHashedAsset ? CacheForever : AlwaysRevalidate;
    }
}
