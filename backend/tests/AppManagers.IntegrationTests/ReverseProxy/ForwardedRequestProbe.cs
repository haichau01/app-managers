using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace AppManagers.IntegrationTests.ReverseProxy;

/// <summary>
/// Máy chủ test trong bộ nhớ không có địa chỉ người gửi. Bộ lọc này chạy trước cả app:
/// đặt địa chỉ người gửi theo header thử, rồi trả lại scheme và địa chỉ mà app thấy sau khi xử lý X-Forwarded-*.
/// </summary>
internal sealed class ForwardedRequestProbe : IStartupFilter
{
    public const string RemoteIpHeader = "X-Test-Remote-Ip";
    public const string SeenSchemeHeader = "X-Test-Seen-Scheme";
    public const string SeenRemoteIpHeader = "X-Test-Seen-Remote-Ip";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers[RemoteIpHeader].ToString());
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[SeenSchemeHeader] = context.Request.Scheme;
                context.Response.Headers[SeenRemoteIpHeader] = context.Connection.RemoteIpAddress?.ToString();
                return Task.CompletedTask;
            });
            await nextMiddleware(context);
        });
        next(app);
    };
}
