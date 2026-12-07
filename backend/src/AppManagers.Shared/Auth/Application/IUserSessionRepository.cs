using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

public interface IUserSessionRepository
{
    void Add(UserSession session);

    /// <summary>Phiên chưa kết thúc có mã băm này, kèm người dùng; không có thì trả null.</summary>
    Task<OpenSession?> FindOpenByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Ghi lần dùng cuối ngay, không cần transaction: chỉ một câu lệnh, không ảnh hưởng dữ liệu khác.</summary>
    Task TouchAsync(long sessionId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Kết thúc một phiên; phiên đã kết thúc thì giữ nguyên giờ kết thúc cũ.</summary>
    Task EndAsync(long sessionId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>T6: người khác đăng nhập trên máy này thì phiên đang mở của máy kết thúc.</summary>
    Task EndOpenOnDeviceAsync(long deviceId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Mục 9.3: đổi hoặc đặt lại mật khẩu, khoá người dùng thì kết thúc mọi phiên của người đó.</summary>
    Task EndAllOpenOfUserAsync(long userId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Tên đăng nhập của người còn phiên dùng được (chưa kết thúc, chưa quá hạn), không trùng, theo thứ tự chữ.</summary>
    Task<IReadOnlyList<string>> ListUsernamesWithOpenSessionsAsync(DateTimeOffset now, CancellationToken cancellationToken);
}

/// <summary>Phiên đang mở và người dùng của phiên, đủ để kiểm tra từng yêu cầu.</summary>
public sealed record OpenSession(long SessionId, DateTimeOffset LastUsedAt, long UserId, string? LastName, string FirstName, UserRole Role, UserStatus Status);
