using System.Security.Claims;
using AppManagers.Host.Auth;
using AppManagers.Shared.Records;
using Microsoft.AspNetCore.Http;

namespace AppManagers.UnitTests.Host;

public sealed class HttpCurrentUserTests
{
    [Fact]
    public void SignedInUserIsTheActor()
    {
        var currentUser = CreateFor(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "42")], "cookie")));

        Assert.Equal(ActorType.User, currentUser.ActorType);
        Assert.Equal(42, currentUser.UserId);
    }

    // Ghi khi chưa đăng nhập là lỗi phân quyền ở endpoint: dừng thay vì ghi nhật ký thiếu người làm
    [Fact]
    public void ReadingUserWithoutSignInFails()
    {
        var currentUser = CreateFor(new ClaimsPrincipal(new ClaimsIdentity()));

        Assert.Throws<InvalidOperationException>(() => currentUser.UserId);
    }

    private static HttpCurrentUser CreateFor(ClaimsPrincipal user) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = user } });
}
