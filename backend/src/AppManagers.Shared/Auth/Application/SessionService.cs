using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Kiểm tra phiên của từng yêu cầu và đăng xuất (F01, mục 9.3 phien_dang_nhap).</summary>
public sealed class SessionService(IUserSessionRepository sessions, ISessionTokens sessionTokens, TimeProvider timeProvider)
{
    // Mã phiên app nhận lúc đăng nhập ngắn hơn nhiều; chuỗi dài hơn chắc chắn sai, không cần băm và tra
    private const int MaxTokenLength = 100;

    // Không ghi lần dùng cuối ở mọi yêu cầu, để mỗi lần mở màn không thêm một lần ghi; hạn 30 ngày nên lệch vài phút không sao
    private static readonly TimeSpan TouchInterval = TimeSpan.FromMinutes(5);

    /// <returns>Người đăng nhập, hoặc null khi phiên không có, đã kết thúc, quá 30 ngày hay người dùng bị khoá.</returns>
    public async Task<SignedInUser?> AuthenticateAsync(string token, CancellationToken cancellationToken)
    {
        if (token.Length is 0 or > MaxTokenLength)
        {
            return null;
        }

        var session = await sessions.FindOpenByTokenHashAsync(sessionTokens.Hash(token), cancellationToken);
        var now = timeProvider.GetUtcNow();
        if (session is null || UserSession.HasExpired(session.LastUsedAt, now) || session.Status == UserStatus.Locked)
        {
            return null;
        }

        if (now - session.LastUsedAt >= TouchInterval)
        {
            await sessions.TouchAsync(session.SessionId, now, cancellationToken);
        }

        return new SignedInUser(
            session.UserId,
            session.SessionId,
            session.FirstName,
            User.ComposeFullName(session.LastName, session.FirstName),
            session.Role);
    }

    public Task LogoutAsync(long sessionId, CancellationToken cancellationToken) =>
        sessions.EndAsync(sessionId, timeProvider.GetUtcNow(), cancellationToken);
}
