using Microsoft.Net.Http.Headers;

namespace AppManagers.Host.Security;

/// <summary>
/// Header bảo mật đặt ở app chứ không ở Caddy, để máy ở tiệm và VPS giống nhau và test được.
/// HSTS đặt ở Caddy của bộ thật: đặt cho localhost thì trình duyệt chặn luôn Vite chạy http.
/// </summary>
internal static class SecurityHeaders
{
    private const string ApiPrefix = "/api";

    // Chỉ chạy script, kiểu, ảnh và gọi API từ chính app; không cho trang khác nhúng hay đổi địa chỉ gốc.
    // Bản build của Vite không có script viết thẳng trong trang nên không cần 'unsafe-inline'
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self'; connect-src 'self'; "
        + "object-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'";

    // App không dùng camera, micro, vị trí, thanh toán của trình duyệt
    private const string PermissionsPolicy = "camera=(), microphone=(), geolocation=(), payment=()";

    public static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            // Đặt ngay trước khi gửi phản hồi: lỗi 500 xoá mọi header đã đặt trước đó
            context.Response.OnStarting(() =>
            {
                AddHeaders(context);
                return Task.CompletedTask;
            });
            await next(context);
        });
        return app;
    }

    private static void AddHeaders(HttpContext context)
    {
        var headers = context.Response.Headers;

        // Không cho trình duyệt đoán kiểu file khác với kiểu máy chủ báo
        headers[HeaderNames.XContentTypeOptions] = "nosniff";

        // Không cho trang khác nhúng app vào khung để lừa bấm nút
        headers[HeaderNames.XFrameOptions] = "DENY";

        // Không gửi đường dẫn trong app (có thể có mã đơn) sang trang khác
        headers["Referrer-Policy"] = "same-origin";

        headers[HeaderNames.ContentSecurityPolicy] = ContentSecurityPolicy;
        headers["Permissions-Policy"] = PermissionsPolicy;

        // Trang khác mở app trong cửa sổ mới thì không điều khiển được cửa sổ đó
        headers["Cross-Origin-Opener-Policy"] = "same-origin";

        // Điện thoại không được lưu giá vốn, báo cáo, quỹ (mục 16.2), kể cả trong bộ nhớ đệm của trình duyệt
        var isApi = context.Request.Path.StartsWithSegments(ApiPrefix);
        if (isApi && !headers.ContainsKey(HeaderNames.CacheControl))
        {
            headers[HeaderNames.CacheControl] = "no-store";
        }
    }
}
