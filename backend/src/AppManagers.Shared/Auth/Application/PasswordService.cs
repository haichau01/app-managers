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

    public Task ChangeOwnPasswordAsync(long userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        // Kiểm tra trước khi băm: sau khi băm không biết mật khẩu dài bao nhiêu
        User.EnsurePasswordAllowed(newPassword);
        var newPasswordHash = passwordHasher.Hash(newPassword);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var user = await users.FindByIdForUpdateAsync(userId, transactionToken)
                    ?? throw new InvalidOperationException("Người đăng nhập không còn trong cơ sở dữ liệu.");

                // Người cầm máy đang đăng nhập chưa chắc là chủ tài khoản: hỏi lại mật khẩu cũ
                if (passwordHasher.Verify(user.PasswordHash, currentPassword) == PasswordCheck.Wrong)
                {
                    throw new BusinessRuleException(BusinessRuleKind.Invalid, CurrentPasswordWrongCode, "Mật khẩu hiện tại không đúng.");
                }

                user.ReplacePasswordHash(newPasswordHash, timeProvider.GetUtcNow());
                await EndSessionsAndLogAsync(user.Id, "CHANGE_PASSWORD", transactionToken);
                return true;
            },
            cancellationToken);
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
                    ?? throw new BusinessRuleException(BusinessRuleKind.NotFound, "USER_NOT_FOUND", "Không có người dùng với tên đăng nhập này.");

                user.ResetPassword(newPasswordHash, timeProvider.GetUtcNow());
                await EndSessionsAndLogAsync(user.Id, "RESET_PASSWORD", transactionToken);
                return true;
            },
            cancellationToken);
    }

    private async Task EndSessionsAndLogAsync(long userId, string auditAction, CancellationToken cancellationToken)
    {
        // Mục 9.3: đổi hoặc đặt lại mật khẩu thì kết thúc mọi phiên, kể cả máy bị lộ mật khẩu cũ
        await sessions.EndAllOpenOfUserAsync(userId, timeProvider.GetUtcNow(), cancellationToken);

        // Không ghi mật khẩu hay mã băm vào nhật ký (mục 16.2), chỉ ghi là đã đổi
        auditLogger.Log(auditAction, "users", userId, null, null);
    }
}
