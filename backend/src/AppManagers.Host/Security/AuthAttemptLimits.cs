using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Host.Security;

/// <summary>
/// T36 (mục 11.3, thay T21): một địa chỉ thử đăng nhập quá 10 lần trong 15 phút với cùng một tên, hoặc đổi mật khẩu
/// quá 10 lần với cùng một tài khoản, thì bị tạm chặn với tên đó (429). Mọi lần thử từ một địa chỉ cộng lại quá 60 lần
/// thì chặn cả địa chỉ, để không ai làm máy chủ chậm vì băm mật khẩu liên tục.
/// Chia theo cả tên vì máy chủ có thể thấy mọi điện thoại chung một địa chỉ (Docker Desktop, VPS).
/// Sau Caddy, địa chỉ là của điện thoại hoặc của mạng ảo, vì app chỉ tin header của Caddy.
/// </summary>
internal sealed class AuthAttemptLimiter : IDisposable
{
    private const int AccountPermitLimit = 10;
    private const int AddressPermitLimit = 60;

    // Không đọc được địa chỉ (chỉ gặp khi chạy thử trong bộ nhớ) thì gộp chung một nhóm, vẫn bị giới hạn
    private const string UnknownAddress = "unknown";

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly PartitionedRateLimiter<string> _accountLimiter = CreateLimiter(AccountPermitLimit);
    private readonly PartitionedRateLimiter<string> _addressLimiter = CreateLimiter(AddressPermitLimit);

    /// <returns>Được thử hay đã quá giới hạn.</returns>
    public bool TryAcquireLogin(IPAddress? address, string username) =>
        TryAcquire(address, $"login:{User.NormalizeUsername(username)}");

    /// <returns>Được thử hay đã quá giới hạn.</returns>
    public bool TryAcquirePasswordChange(IPAddress? address, long userId) =>
        TryAcquire(address, $"user:{userId.ToString(CultureInfo.InvariantCulture)}");

    public void Dispose()
    {
        _accountLimiter.Dispose();
        _addressLimiter.Dispose();
    }

    private bool TryAcquire(IPAddress? address, string account)
    {
        var addressKey = address?.ToString() ?? UnknownAddress;

        // Địa chỉ đã hết lượt thì dừng ngay, không tạo thêm bộ đếm cho tên mới: người lạ đổi tên liên tục làm đầy bộ nhớ
        using (var remaining = _addressLimiter.AttemptAcquire(addressKey, permitCount: 0))
        {
            if (!remaining.IsAcquired)
            {
                return false;
            }
        }

        // Xét tên trước: tên đã bị chặn thì không tính thêm vào hạn mức chung của địa chỉ
        using var accountLease = _accountLimiter.AttemptAcquire($"{addressKey}|{account}");
        if (!accountLease.IsAcquired)
        {
            return false;
        }

        using var addressLease = _addressLimiter.AttemptAcquire(addressKey);
        return addressLease.IsAcquired;
    }

    private static PartitionedRateLimiter<string> CreateLimiter(int permitLimit) =>
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = Window, QueueLimit = 0 }));
}

internal static class AuthAttemptLimits
{
    public static IServiceCollection AddAuthAttemptLimits(this IServiceCollection services) =>
        services.AddSingleton<AuthAttemptLimiter>();

    /// <summary>Không có nội dung: UseStatusCodePages trả ProblemDetails có mã TOO_MANY_ATTEMPTS.</summary>
    public static IResult TooManyAttempts() => Results.StatusCode(StatusCodes.Status429TooManyRequests);
}
