using System.Security.Claims;
using System.Text;
using AppManagers.Host.Auth;
using AppManagers.Host.Security;
using AppManagers.Shared.Auth;
using AppManagers.Shared.Backup;
using Microsoft.AspNetCore.Mvc;

namespace AppManagers.Host.Backup;

/// <summary>Sao lưu dữ liệu về máy (F50, M26): chỉ cấp cao nhất (mục 2.1, 4.11).</summary>
internal static class BackupEndpoints
{
    // Mức chung là 256 KB (Program.cs). File đo được 341 MB với 315 MB ảnh; chỉ cấp cao nhất gửi được
    private const long MaxUploadBytes = 4L * 1024 * 1024 * 1024;

    public static IEndpointRouteBuilder MapBackupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var backups = endpoints.MapGroup("/api/backups").RequireAuthorization(AuthorizationPolicies.SuperAdmin);

        backups.MapGet("/last-downloads", (BackupDownloadService service, CancellationToken cancellationToken) =>
            service.ListLastDownloadsAsync(cancellationToken));
        // POST vì nội dung có mật khẩu và việc tải có ghi nhật ký
        backups.MapPost("/download", DownloadAsync);
        backups.MapPost("/compare", CompareAsync).WithMetadata(new RequestSizeLimitAttribute(MaxUploadBytes));
        backups.MapPost("/import", ImportAsync).WithMetadata(new RequestSizeLimitAttribute(MaxUploadBytes));

        // Nạp rửa xe xong là mọi phiên đã hết, kể cả của người vừa nạp, nên hỏi kết quả phải không cần đăng nhập.
        // Chỉ ai có mã lần nạp (máy vừa nạp tự sinh) mới hỏi được, và chỉ biết xong hay chưa
        endpoints.MapGet("/api/backups/imports/{importId:guid}", FindImportStatusAsync).AllowAnonymous();

        return endpoints;
    }

    private static async Task<ImportStatusResponse> FindImportStatusAsync(
        Guid importId, BackupImportService service, CancellationToken cancellationToken) =>
        new(await service.FindStatusAsync(importId, cancellationToken));

    private static async Task<IResult> CompareAsync(
        HttpRequest request,
        ClaimsPrincipal user,
        BackupImportService service,
        AuthAttemptLimiter attemptLimiter,
        CancellationToken cancellationToken)
    {
        var userId = SessionClaims.ReadUserId(user);
        if (!attemptLimiter.TryAcquirePasswordChange(request.HttpContext.Connection.RemoteIpAddress, userId))
        {
            return AuthAttemptLimits.TooManyAttempts();
        }

        if (await BackupUpload.ReadAsync<CompareBackupBody>(request, cancellationToken) is not var (body, file))
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest);
        }

        return Results.Ok(await service.CompareAsync(
            userId, body.CurrentPassword ?? "", body.FilePassword ?? "", file, cancellationToken));
    }

    private static async Task<IResult> ImportAsync(
        HttpRequest request,
        ClaimsPrincipal user,
        BackupImportService service,
        AuthAttemptLimiter attemptLimiter,
        CancellationToken cancellationToken)
    {
        var userId = SessionClaims.ReadUserId(user);
        if (!attemptLimiter.TryAcquirePasswordChange(request.HttpContext.Connection.RemoteIpAddress, userId))
        {
            return AuthAttemptLimits.TooManyAttempts();
        }

        if (await BackupUpload.ReadAsync<ImportBackupBody>(request, cancellationToken) is not var (body, file))
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest);
        }

        await service.ImportNewerAsync(
            userId,
            new ImportBackupRequest(body.ImportId, body.Modules ?? [], body.ShopName ?? ""),
            body.CurrentPassword ?? "",
            body.FilePassword ?? "",
            file,
            cancellationToken);
        return Results.NoContent();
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

    internal sealed record ImportStatusResponse(BackupImportStatus Status);

    internal sealed record CompareBackupBody(string? CurrentPassword, string? FilePassword)
    {
#pragma warning disable CA1822
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append("CurrentPassword = ***, FilePassword = ***");
            return true;
        }
#pragma warning restore CA1822
    }

    internal sealed record ImportBackupBody(
        Guid ImportId, IReadOnlyList<string>? Modules, string? ShopName, string? CurrentPassword, string? FilePassword)
    {
#pragma warning disable CA1822
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append("CurrentPassword = ***, FilePassword = ***");
            return true;
        }
#pragma warning restore CA1822
    }
}
