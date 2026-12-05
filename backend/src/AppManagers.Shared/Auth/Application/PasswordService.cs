using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Đổi mật khẩu của chính mình (F01) và admin đặt lại mật khẩu (mục 16.6). Cả hai kết thúc mọi phiên của người đó (mục 9.3).</summary>
public sealed class PasswordService(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IUserSessionRepository sessions,
    IPasswordHasher passwordHasher,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public const string CurrentPasswordWrongCode = "CURRENT_PASSWORD_WRONG";
    public const string UserNotFoundCode = "USER_NOT_FOUND";

    // Tên việc ghi nhật ký (.claude/glossary.md)
    private const string ChangePasswordAction = "CHANGE_PASSWORD";
    private const string ResetPasswordAction = "RESET_PASSWORD";
    private const string UsersTable = "users";

    public async Task ChangeOwnPasswordAsync(long userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        // Kiểm tra độ dài trước khi băm: sau khi băm không biết mật khẩu dài bao nhiêu
        User.EnsurePasswordAllowed(newPassword);

        // Không mật khẩu nào dài hơn mức tối đa, nên khỏi tốn công băm chuỗi quá dài
        if (currentPassword.Length > User.MaxPasswordLength)
        {
            throw CurrentPasswordWrong();
        }

        // Lần sai phải được lưu rồi mới báo lỗi (T22), nên transaction trả kết quả thay vì ném lỗi bên trong
        var outcome = await unitOfWork.RunInTransactionAsync(
            transactionToken => AttemptChangeAsync(userId, currentPassword, newPassword, transactionToken),
            cancellationToken);

        switch (outcome)
        {
            case ChangeOutcome.Changed:
                return;
            case ChangeOutcome.TemporarilyLocked:
                throw LoginService.TemporarilyLockedError();
            default:
                throw CurrentPasswordWrong();
        }
    }

    private async Task<ChangeOutcome> AttemptChangeAsync(long userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdForUpdateAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Người đăng nhập không còn trong cơ sở dữ liệu.");
        var now = timeProvider.GetUtcNow();

        // T22: người cầm máy đang đăng nhập chưa chắc là chủ tài khoản, nên hỏi lại mật khẩu cũ
        // và tính lần sai vào 5 lần sai như đăng nhập; đang khoá tạm thì không thử
        if (user.IsTemporarilyLocked(now))
        {
            return ChangeOutcome.TemporarilyLocked;
        }

        // Chỉ băm mật khẩu mới khi mật khẩu cũ đúng, để mỗi lần thử sai không tốn công băm hai lần
        if (passwordHasher.Verify(user.PasswordHash, currentPassword) == PasswordCheck.Wrong)
        {
            user.RecordFailedLogin(now);
            return user.IsTemporarilyLocked(now) ? ChangeOutcome.TemporarilyLocked : ChangeOutcome.CurrentPasswordWrong;
        }

        // Nhập đúng mật khẩu thì chuỗi sai liên tiếp kết thúc, như khi đăng nhập đúng
        user.RecordSuccessfulLogin(now);
        user.ReplacePasswordHash(passwordHasher.Hash(newPassword), now);
        await EndSessionsAndLogAsync(user.Id, ChangePasswordAction, cancellationToken);
        return ChangeOutcome.Changed;
    }

    /// <summary>Lệnh reset-password trên máy chủ, sau khi admin đã xác minh đúng người (mục 16.6).</summary>
    public Task ResetPasswordAsync(string username, string newPassword, CancellationToken cancellationToken)
    {
        User.EnsurePasswordAllowed(newPassword);
        var newPasswordHash = passwordHasher.Hash(newPassword);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var user = await users.FindByUsernameForUpdateAsync(User.NormalizeUsername(username), transactionToken)
                    ?? throw new BusinessRuleException(BusinessRuleKind.NotFound, UserNotFoundCode, "Không có người dùng với tên đăng nhập này.");

                user.ResetPassword(newPasswordHash, timeProvider.GetUtcNow());
                await EndSessionsAndLogAsync(user.Id, ResetPasswordAction, transactionToken);
            },
            cancellationToken);
    }

    /// <summary>Chủ tiệm đặt lại mật khẩu ở M20 (T30). Không tự đặt lại cho mình (T29): dùng đổi mật khẩu, có hỏi mật khẩu hiện tại.</summary>
    public Task ResetUserPasswordAsync(long actorUserId, long userId, string newPassword, CancellationToken cancellationToken)
    {
        if (userId == actorUserId)
        {
            throw UserAdministrationService.CannotChangeSelf();
        }

        User.EnsurePasswordAllowed(newPassword);
        var newPasswordHash = passwordHasher.Hash(newPassword);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var user = await users.FindByIdForUpdateAsync(userId, transactionToken) ?? throw UserAdministrationService.UserNotFound();

                user.ResetPassword(newPasswordHash, timeProvider.GetUtcNow());
                await EndSessionsAndLogAsync(user.Id, ResetPasswordAction, transactionToken);
            },
            cancellationToken);
    }

    private static BusinessRuleException CurrentPasswordWrong() =>
        new(BusinessRuleKind.Invalid, CurrentPasswordWrongCode, "Mật khẩu hiện tại không đúng.");

    private async Task EndSessionsAndLogAsync(long userId, string auditAction, CancellationToken cancellationToken)
    {
        // Mục 9.3: đổi hoặc đặt lại mật khẩu thì kết thúc mọi phiên, kể cả máy bị lộ mật khẩu cũ
        await sessions.EndAllOpenOfUserAsync(userId, timeProvider.GetUtcNow(), cancellationToken);

        // Không ghi mật khẩu hay mã băm vào nhật ký (mục 16.2), chỉ ghi là đã đổi
        auditLogger.Log(auditAction, UsersTable, userId, null, null);
    }

    private enum ChangeOutcome
    {
        Changed,
        CurrentPasswordWrong,
        TemporarilyLocked,
    }
}
