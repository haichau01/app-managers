using System.Globalization;
using System.Security.Claims;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;

namespace AppManagers.Host.Auth;

/// <summary>
/// Người đang thao tác trên app: người đăng nhập của yêu cầu HTTP hiện tại, id lấy từ claim
/// <see cref="ClaimTypes.NameIdentifier"/> do <see cref="SessionAuthenticationHandler"/> đặt.
/// </summary>
public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    // Trên app mọi thay đổi đều do người dùng làm; lệnh trên máy chủ dùng nguồn ADMIN (T3)
    public ActorType ActorType => ActorType.User;

    public long? UserId => ReadSignedInUserId();

    private long ReadSignedInUserId()
    {
        // Không có người đăng nhập mà vẫn ghi thì là lỗi phân quyền ở endpoint: dừng, không ghi nhật ký thiếu người làm
        var userIdClaim = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Chưa có người đăng nhập cho yêu cầu này.");

        return long.Parse(userIdClaim, CultureInfo.InvariantCulture);
    }
}
