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

    public async Task ChangeOwnPasswordAsync(long userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        // Kiểm tra độ dài trước khi băm: sau khi băm không biết mật khẩu dài bao nhiêu
        User.EnsurePasswordAllowed(newPassword);

        await WithCurrentPasswordAsync(
            userId,
            currentPassword,
            async (user, transactionToken) =>
            {
                user.ReplacePasswordHash(passwordHasher.Hash(newPassword), timeProvider.GetUtcNow());
                await EndSessionsAndLogAsync(user.Id, UserAudit.ChangePasswordAction, transactionToken);
            },
            cancellationToken);
    }

    /// <summary>
    /// Hỏi lại mật khẩu trước việc quan trọng, ví dụ tải bản sao lưu (M26). Nhập sai tính vào 5 lần sai như đổi mật khẩu (T22).
    /// </summary>
    public Task ConfirmOwnPasswordAsync(long userId, string currentPassword, CancellationToken cancellationToken) =>
        WithCurrentPasswordAsync(userId, currentPassword, (_, _) => Task.CompletedTask, cancellationToken);

    /// <param name="onCorrect">Việc làm khi mật khẩu đúng, trong cùng transaction.</param>
    private async Task WithCurrentPasswordAsync(
        long userId, string currentPassword, Func<User, CancellationToken, Task> onCorrect, CancellationToken cancellationToken)
    {
        // Không mật khẩu nào dài hơn mức tối đa, nên khỏi tốn công băm chuỗi quá dài
        if (currentPassword.Length > User.MaxPasswordLength)
        {
            throw CurrentPasswordWrong();
        }

        // Lần sai phải được lưu rồi mới báo lỗi (T22), nên transaction trả kết quả thay vì ném lỗi bên trong
        var outcome = await unitOfWork.RunInTransactionAsync(
            transactionToken => AttemptAsync(userId, currentPassword, onCorrect, transactionToken),
            cancellationToken);

        switch (outcome)
        {
            case CurrentPasswordOutcome.Correct:
                return;
            case CurrentPasswordOutcome.TemporarilyLocked:
                throw LoginService.TemporarilyLockedError();
            default:
                throw CurrentPasswordWrong();
        }
    }

    private async Task<CurrentPasswordOutcome> AttemptAsync(
        long userId, string currentPassword, Func<User, CancellationToken, Task> onCorrect, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdForUpdateAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Người đăng nhập không còn trong cơ sở dữ liệu.");
        var now = timeProvider.GetUtcNow();

        // T22: người cầm máy đang đăng nhập chưa chắc là chủ tài khoản, nên hỏi lại mật khẩu cũ
        // và tính lần sai vào 5 lần sai như đăng nhập; đang khoá tạm thì không thử
        if (user.IsTemporarilyLocked(now))
        {
            return CurrentPasswordOutcome.TemporarilyLocked;
        }

        // Chỉ băm mật khẩu mới khi mật khẩu cũ đúng, để mỗi lần thử sai không tốn công băm hai lần
        if (passwordHasher.Verify(user.PasswordHash, currentPassword) == PasswordCheck.Wrong)
        {
            var isNowLocked = UserAudit.RecordFailedLogin(auditLogger, user, now);
            return isNowLocked ? CurrentPasswordOutcome.TemporarilyLocked : CurrentPasswordOutcome.Wrong;
        }

        // Nhập đúng mật khẩu thì chuỗi sai liên tiếp kết thúc, như khi đăng nhập đúng
        user.RecordSuccessfulLogin(now);
        await onCorrect(user, cancellationToken);
        return CurrentPasswordOutcome.Correct;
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
                    ?? throw UserErrors.UserNotFound("Không có người dùng với tên đăng nhập này.");

                user.ResetPassword(newPasswordHash, timeProvider.GetUtcNow());
                await EndSessionsAndLogAsync(user.Id, UserAudit.ResetPasswordAction, transactionToken);
            },
            cancellationToken);
    }

    /// <summary>Chủ tiệm đặt lại mật khẩu cho thu ngân, cấp cao nhất cho cả chủ tiệm, ở M20 (T30, bảng 2.2). Không tự đặt lại cho mình (T29): dùng đổi mật khẩu, có hỏi mật khẩu hiện tại.</summary>
    public Task ResetUserPasswordAsync(long actorUserId, long userId, string newPassword, CancellationToken cancellationToken)
    {
        if (userId == actorUserId)
        {
            throw UserErrors.CannotChangeSelf();
        }

        User.EnsurePasswordAllowed(newPassword);
        var newPasswordHash = passwordHasher.Hash(newPassword);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (user, actorRole, _) = await UserAdministrationLocks.LockAsync(users, actorUserId, userId, transactionToken);
                if (!UserAdministrationScope.CanResetPassword(actorRole, user.Role))
                {
                    throw UserErrors.SuperAdminOnly();
                }

                user.ResetPassword(newPasswordHash, timeProvider.GetUtcNow());
                await EndSessionsAndLogAsync(user.Id, UserAudit.ResetPasswordAction, transactionToken);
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
        auditLogger.Log(auditAction, UserAudit.UsersTable, userId, null, null);
    }

    private enum CurrentPasswordOutcome
    {
        Correct,
        Wrong,
        TemporarilyLocked,
    }
}
