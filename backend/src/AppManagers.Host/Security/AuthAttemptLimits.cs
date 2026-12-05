using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace AppManagers.Host.Security;

/// <summary>
/// T21 (mục 11.3): một máy thử đăng nhập hoặc đổi mật khẩu quá 10 lần trong 15 phút thì tạm chặn máy đó (429),
/// để người lạ trong Wi-Fi tiệm không khoá mãi được tài khoản và không làm máy chủ chậm vì băm mật khẩu liên tục.
/// Chia theo địa chỉ máy gửi; sau Caddy, địa chỉ này là của điện thoại vì app chỉ tin header của Caddy.
/// </summary>
internal static class AuthAttemptLimits
{
    public const string PolicyName = "auth-attempts";

    private const int PermitLimit = 10;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    // Không đọc được địa chỉ (chỉ gặp khi chạy thử trong bộ nhớ) thì gộp chung một nhóm, vẫn bị giới hạn
    private const string UnknownAddress = "unknown";

    public static IServiceCollection AddAuthAttemptLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            // Không ghi nội dung: UseStatusCodePages trả ProblemDetails có mã TOO_MANY_ATTEMPTS
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PolicyName, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? UnknownAddress,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = PermitLimit, Window = Window, QueueLimit = 0 }));
        });
}
