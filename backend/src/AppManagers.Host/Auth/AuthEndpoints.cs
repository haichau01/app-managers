using System.Globalization;
using System.Security.Claims;
using System.Text;
using AppManagers.Shared.Auth.Application;
using AppManagers.Host.Security;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Host.Auth;

/// <summary>Đăng nhập, đăng xuất, đổi mật khẩu (F01, M01). Cả hai vai trò đều dùng được (bảng 2.2).</summary>
internal static class AuthEndpoints
{
    // Tên thật tối đa 30 ký tự (M20); dư chỗ cho khoảng trắng gõ thừa
    private const int MaxTypedUsernameLength = 100;

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth");

        auth.MapPost("/login", LoginAsync).AllowAnonymous();
        // Phiên đã hết ở máy chủ vẫn đăng xuất được: chỉ xoá cookie, app không phải báo "phiên đã hết" khi người dùng tự đăng xuất
        auth.MapPost("/logout", LogoutAsync).AllowAnonymous();
        auth.MapGet("/me", GetCurrentUser);
        auth.MapPost("/change-password", ChangePasswordAsync);

        return endpoints;
    }

    private static async Task<IResult> LoginAsync(
        LoginBody body,
        LoginService loginService,
        AuthAttemptLimiter attemptLimiter,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        // Tên được giữ trong bộ đếm 15 phút; tên dài bất thường chắc chắn sai nên coi như để trống, không giữ chữ người lạ gửi
        var username = body.Username is { Length: <= MaxTypedUsernameLength } typed ? typed : "";

        // T36: xét trước khi băm mật khẩu, để thử dồn không làm máy chủ chậm
        if (!attemptLimiter.TryAcquireLogin(httpContext.Connection.RemoteIpAddress, username))
        {
            return AuthAttemptLimits.TooManyAttempts();
        }

        // Thiếu trường thì coi như để trống: use case báo "sai tên hoặc mật khẩu" như mọi lần sai khác
        var request = new LoginRequest(username, body.Password ?? "", body.InstallationId ?? "", body.DeviceName);
        var result = await loginService.LoginAsync(request, cancellationToken);

        SessionCookie.Write(httpContext.Response, result.SessionToken);
        return Results.Ok(new CurrentUserResponse(result.User.UserId, result.User.FirstName, result.User.FullName, result.User.Role));
    }

    private static async Task<IResult> LogoutAsync(
        ClaimsPrincipal user,
        SessionService sessionService,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        if (SessionClaims.FindSessionId(user) is { } sessionId)
        {
            await sessionService.LogoutAsync(sessionId, cancellationToken);
        }

        EndSessionOnThisDevice(response);
        return Results.NoContent();
    }

    private static CurrentUserResponse GetCurrentUser(ClaimsPrincipal user) =>
        new(SessionClaims.ReadUserId(user), SessionClaims.ReadFirstName(user), SessionClaims.ReadFullName(user), SessionClaims.ReadRole(user));

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordBody body,
        ClaimsPrincipal user,
        PasswordService passwordService,
        AuthAttemptLimiter attemptLimiter,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var userId = SessionClaims.ReadUserId(user);
        if (!attemptLimiter.TryAcquirePasswordChange(httpContext.Connection.RemoteIpAddress, userId))
        {
            return AuthAttemptLimits.TooManyAttempts();
        }

        await passwordService.ChangeOwnPasswordAsync(userId, body.CurrentPassword ?? "", body.NewPassword ?? "", cancellationToken);

        // Mọi phiên đã kết thúc, kể cả phiên này (mục 9.3): người dùng đăng nhập lại bằng mật khẩu mới
        EndSessionOnThisDevice(httpContext.Response);
        return Results.NoContent();
    }

    private static void EndSessionOnThisDevice(HttpResponse response)
    {
        SessionCookie.Delete(response);

        // Chỉ xoá bộ nhớ đệm của trình duyệt. Không xoá "storage": máy phải giữ mã cài đặt và đơn chờ đồng bộ (mục 3.3, 16.2);
        // React tự xoá dữ liệu bán hàng khác
        response.Headers["Clear-Site-Data"] = "\"cache\"";
    }

    internal sealed record LoginBody(string? Username, string? Password, string? InstallationId, string? DeviceName)
    {
        // Record tự in mọi thuộc tính khi ToString; lỡ ghi vào log thì không lộ mật khẩu, mã phiên (mục 11.3)
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append(CultureInfo.InvariantCulture, $"Username = {Username}, Password = ***, InstallationId = {InstallationId}, DeviceName = {DeviceName}");
            return true;
        }
    }

    internal sealed record ChangePasswordBody(string? CurrentPassword, string? NewPassword)
    {
        // C# yêu cầu PrintMembers của record là hàm thường, không được static
#pragma warning disable CA1822
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append("CurrentPassword = ***, NewPassword = ***");
            return true;
        }
#pragma warning restore CA1822
    }

    /// <summary>
    /// Không có mật khẩu, mã băm hay mã phiên. Tên cho nút tài khoản, họ tên đầy đủ cho chỗ khác (mục 3.2);
    /// máy chủ ghép sẵn họ tên để React không lặp lại quy tắc ghép.
    /// </summary>
    internal sealed record CurrentUserResponse(long UserId, string FirstName, string FullName, UserRole Role);
}
