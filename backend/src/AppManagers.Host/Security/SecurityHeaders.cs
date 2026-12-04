using Microsoft.Net.Http.Headers;

namespace AppManagers.Host.Security;

/// <summary>
/// Header bảo mật đặt ở app chứ không ở Caddy, để máy ở tiệm và VPS giống nhau và test được.
/// HSTS đặt ở Caddy của bộ thật: đặt cho localhost thì trình duyệt chặn luôn Vite chạy http.
/// </summary>
internal static class SecurityHeaders
{
    public static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;

            // Không cho trình duyệt đoán kiểu file khác với kiểu máy chủ báo
            headers[HeaderNames.XContentTypeOptions] = "nosniff";

            // Không cho trang khác nhúng app vào khung để lừa bấm nút
            headers[HeaderNames.XFrameOptions] = "DENY";

            // Không gửi đường dẫn trong app (có thể có mã đơn) sang trang khác
            headers["Referrer-Policy"] = "same-origin";

            await next(context);
        });
        return app;
    }
}
