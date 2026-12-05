using System.Globalization;
using System.Security.Claims;
using AppManagers.Shared.Auth;
using CarWash.Application.Sales;

namespace CarWash.Api.Sales;

/// <summary>Dựng người đang bán từ phiên đăng nhập; endpoint bán hàng luôn bắt buộc đăng nhập.</summary>
internal static class SalesActors
{
    public static SalesActor From(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Phiên đăng nhập thiếu id người dùng.");
        return new SalesActor(long.Parse(userId, CultureInfo.InvariantCulture), user.IsInRole(AuthorizationPolicies.OwnerRole));
    }
}
