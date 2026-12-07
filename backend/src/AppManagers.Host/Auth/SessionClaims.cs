using System.Globalization;
using System.Security.Claims;
using AppManagers.Shared.Auth;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Host.Auth;

/// <summary>Một chỗ ghi và đọc claim của phiên, để chỗ đọc không lệch với chỗ ghi.</summary>
internal static class SessionClaims
{
    // Id phiên, để đăng xuất đúng phiên của máy này
    private const string SessionIdType = SessionClaimTypes.SessionId;

    public static Claim[] Create(SignedInUser user) =>
    [
        new(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
        new(SessionIdType, user.SessionId.ToString(CultureInfo.InvariantCulture)),
        new(ClaimTypes.GivenName, user.FirstName),
        new(ClaimTypes.Name, user.FullName),
        new(ClaimTypes.Role, user.Role.ToString()),
    ];

    /// <summary>Id người đăng nhập; null khi yêu cầu chưa đăng nhập.</summary>
    public static long? FindUserId(ClaimsPrincipal principal) => FindLong(principal, ClaimTypes.NameIdentifier);

    /// <summary>Id phiên của máy này; null khi yêu cầu chưa đăng nhập.</summary>
    public static long? FindSessionId(ClaimsPrincipal principal) => FindLong(principal, SessionIdType);

    /// <summary>Chỉ gọi ở endpoint bắt buộc đăng nhập.</summary>
    public static long ReadUserId(ClaimsPrincipal principal) =>
        FindUserId(principal) ?? throw MissingClaim(ClaimTypes.NameIdentifier);

    public static string ReadFirstName(ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.GivenName) ?? throw MissingClaim(ClaimTypes.GivenName);

    public static string ReadFullName(ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.Name) ?? throw MissingClaim(ClaimTypes.Name);

    public static UserRole ReadRole(ClaimsPrincipal principal) =>
        Enum.Parse<UserRole>(principal.FindFirstValue(ClaimTypes.Role) ?? throw MissingClaim(ClaimTypes.Role));

    private static long? FindLong(ClaimsPrincipal principal, string claimType)
    {
        var value = principal.FindFirstValue(claimType);
        return value is null ? null : long.Parse(value, CultureInfo.InvariantCulture);
    }

    private static InvalidOperationException MissingClaim(string claimType) =>
        new($"Phiên đăng nhập thiếu claim {claimType}.");
}
