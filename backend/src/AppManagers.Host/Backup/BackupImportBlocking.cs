using AppManagers.Host.Errors;
using AppManagers.Shared.Backup;

namespace AppManagers.Host.Backup;

/// <summary>
/// Trong lúc nạp bản sao lưu, yêu cầu ghi vào phần đang nạp bị báo thử lại (mục 4.11 bước 4, M26). Trả 503 để React coi như
/// chưa tới được máy chủ: đơn đang thu tiền tự gửi lại hoặc vào hàng chờ, không mất. Xem dữ liệu thì không chặn.
/// </summary>
internal static class BackupImportBlocking
{
    private static readonly PathString BackupsPath = "/api/backups";

    public static WebApplication UseBackupImportBlocking(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            if (!IsBlockable(context.Request))
            {
                await next(context);
                return;
            }

            using var write = context.RequestServices.GetRequiredService<BackupImportGate>().TryEnterWrite(AreaOf(context));
            if (write is not null)
            {
                await next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails =
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Extensions = { [ApiProblemDetails.CodeExtensionName] = BackupImportErrors.ImportRunningCode },
                },
            });
        });
        return app;
    }

    private static bool IsBlockable(HttpRequest request) =>
        request.Path.StartsWithSegments("/api")
        && !request.Path.StartsWithSegments(BackupsPath)
        && !HttpMethods.IsGet(request.Method)
        && !HttpMethods.IsHead(request.Method);

    // Đường dẫn /api/<tên phần>/...; còn lại là phần chung
    private static string AreaOf(HttpContext context) =>
        context.RequestServices.GetRequiredService<IBackupWriter>().Modules
            .FirstOrDefault(module => context.Request.Path.StartsWithSegments($"/api/{module.Name}"))?.Name
        ?? BackupImportGate.SharedArea;
}
