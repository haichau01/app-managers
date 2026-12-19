using System.Security.Claims;
using System.Text;
using AppManagers.Host.Auth;
using AppManagers.Host.Security;
using AppManagers.Shared.Auth;
using AppManagers.Shared.Backup;

namespace AppManagers.Host.Backup;

/// <summary>Sao lưu dữ liệu về máy (F50, M26): chỉ cấp cao nhất (mục 2.1, 4.11).</summary>
internal static class BackupEndpoints
{
    public static IEndpointRouteBuilder MapBackupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var backups = endpoints.MapGroup("/api/backups").RequireAuthorization(AuthorizationPolicies.SuperAdmin);

        backups.MapGet("/last-downloads", (BackupDownloadService service, CancellationToken cancellationToken) =>
            service.ListLastDownloadsAsync(cancellationToken));
        // POST vì nội dung có mật khẩu và việc tải có ghi nhật ký
        backups.MapPost("/download", DownloadAsync);

        return endpoints;
    }

    private static async Task<IResult> DownloadAsync(
        DownloadBackupBody body,
        ClaimsPrincipal user,
        BackupDownloadService service,
        AuthAttemptLimiter attemptLimiter,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var userId = SessionClaims.ReadUserId(user);

        // Hỏi lại mật khẩu thì cũng giới hạn số lần thử như đổi mật khẩu (T36)
        if (!attemptLimiter.TryAcquirePasswordChange(httpContext.Connection.RemoteIpAddress, userId))
        {
            return AuthAttemptLimits.TooManyAttempts();
        }

        var download = await service.PrepareAsync(
            userId, body.Modules ?? [], body.CurrentPassword ?? "", body.FilePassword ?? "", cancellationToken);

        return Results.Stream(
            destination => service.WriteAsync(download, destination, cancellationToken),
            "application/octet-stream",
            download.FileName);
    }

    internal sealed record DownloadBackupBody(IReadOnlyList<string>? Modules, string? CurrentPassword, string? FilePassword)
    {
        // C# yêu cầu PrintMembers của record là hàm thường, không được static
#pragma warning disable CA1822
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append("CurrentPassword = ***, FilePassword = ***");
            return true;
        }
#pragma warning restore CA1822
    }
}
