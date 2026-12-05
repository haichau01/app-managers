using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using AppManagers.Shared.Auth.Application;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace AppManagers.Host.Auth;

/// <summary>
/// Đọc cookie phiên, tra bảng user_sessions (mục 6 thiết kế source base). Không chuyển hướng tới trang đăng nhập:
/// chưa đăng nhập trả 401, không có quyền trả 403, để React tự xử lý (bước 6).
/// </summary>
internal sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    SessionService sessionService)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Session";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = SessionCookie.Read(Request);
        if (token is null)
        {
            return AuthenticateResult.NoResult();
        }

        var user = await sessionService.AuthenticateAsync(token, Context.RequestAborted);
        if (user is null)
        {
            // Không ghi mã phiên vào log (mục 16.2)
            return AuthenticateResult.Fail("Phiên không còn hiệu lực.");
        }

        var identity = new ClaimsIdentity(CreateClaims(user), SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    private static Claim[] CreateClaims(SignedInUser user) =>
    [
        new(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
        new(SessionClaimTypes.SessionId, user.SessionId.ToString(CultureInfo.InvariantCulture)),
        new(ClaimTypes.Name, user.DisplayName),
        new(ClaimTypes.Role, user.Role.ToString()),
    ];
}
