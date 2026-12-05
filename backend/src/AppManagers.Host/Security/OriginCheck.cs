using AppManagers.Host.Errors;
using Microsoft.Net.Http.Headers;

namespace AppManagers.Host.Security;

/// <summary>
/// Yêu cầu ghi tới API phải đến từ chính trang của app (mục 6 thiết kế source base): trang lạ không lợi dụng được cookie phiên
/// để gửi thay người dùng. Chạy sau ForwardedHeaders để so đúng địa chỉ gốc sau Caddy.
/// Lúc lập trình Vite chuyển tiếp mà giữ nguyên Host, nên địa chỉ của Vite cũng khớp.
/// </summary>
internal static class OriginCheck
{
    private const string ApiPrefix = "/api";

    public static WebApplication UseOriginCheck(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            if (IsWriteToApi(context.Request) && !ComesFromThisSite(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                var problemDetails = context.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemDetails.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context,
                    ProblemDetails = { Status = StatusCodes.Status403Forbidden, Extensions = { [ApiProblemDetails.CodeExtensionName] = ErrorCodes.OriginNotAllowed } },
                });
                return;
            }

            await next(context);
        });
        return app;
    }

    private static bool IsWriteToApi(HttpRequest request) =>
        request.Path.StartsWithSegments(ApiPrefix)
        && !HttpMethods.IsGet(request.Method)
        && !HttpMethods.IsHead(request.Method)
        && !HttpMethods.IsOptions(request.Method);

    // Trình duyệt luôn gửi Origin với yêu cầu ghi bằng fetch; thiếu Origin thì không chắc nguồn, nên từ chối
    private static bool ComesFromThisSite(HttpRequest request)
    {
        var origin = request.Headers[HeaderNames.Origin].ToString();
        var thisSite = $"{request.Scheme}://{request.Host}";
        return string.Equals(origin, thisSite, StringComparison.OrdinalIgnoreCase);
    }
}
