using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Trash;

namespace AppManagers.Shared.Auth.Application;

/// <summary>
/// Xoá, khôi phục tài khoản của tiệm và quản lý khu (F54, PF26; chỉ cấp cao nhất và quản trị, Host kiểm tra vai trò). Xoá là đăng xuất mọi máy
/// ngay. Đơn, phiếu người đó đã tạo giữ nguyên và vẫn ghi họ tên, kể cả sau khi xoá hẳn.
/// </summary>
public sealed class UserTrashService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IUserRepository users,
    IUserSessionRepository sessions,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public Task<IReadOnlyList<DeletedUser>> ListAsync(CancellationToken cancellationToken) =>
        users.ListDeletedAsync(timeProvider.GetUtcNow() - User.TrashRetention, cancellationToken);

    /// <param name="confirmedUsername">Tên đăng nhập người dùng gõ lại.</param>
    public Task DeleteAsync(long actorUserId, long userId, string? confirmedUsername, CancellationToken cancellationToken)
    {
        // T29: tự xoá là không vào lại được
        if (userId == actorUserId)
        {
            throw UserErrors.CannotChangeSelf();
        }

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var locked = await users.FindForAdministrationAsync(actorUserId, userId, transactionToken);
                var user = locked.SingleOrDefault(candidate => candidate.Id == userId);
                if (user is null || user.Role == UserRole.SuperAdmin)
                {
                    throw UserErrors.UserNotFound();
                }

                DeletionConfirmation.EnsureSameName(user.Username, confirmedUsername);
                if (user.IsActiveOwner && locked.Count(candidate => candidate.IsActiveOwner) <= 1)
                {
                    throw UserErrors.LastOwner("Không xoá được chủ tiệm cuối cùng.");
                }

                var now = timeProvider.GetUtcNow();
                user.MoveToTrash(actorUserId, now);
                await sessions.EndAllOpenOfUserAsync(user.Id, now, transactionToken);
                auditLogger.Log(UserAudit.DeleteUserAction, UserAudit.UsersTable, user.Id, new { user.Username, user.FullName, user.Role }, null);
            },
            cancellationToken);
    }

    public Task RestoreAsync(long userId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var user = await users.FindByIdForUpdateAsync(userId, transactionToken);
                if (user?.DeletedAt is null)
                {
                    throw UserErrors.UserNotFound();
                }

                var now = timeProvider.GetUtcNow();
                if (user.DeletedAt + User.TrashRetention <= now)
                {
                    throw TrashErrors.Expired();
                }

                // Tên đăng nhập có thể vừa được người khác dùng
                await UsernameReservation.ReserveAsync(rowLocks, users, user.Username, transactionToken);
                user.RestoreFromTrash(now);
                auditLogger.Log(UserAudit.RestoreUserAction, UserAudit.UsersTable, user.Id, null, new { user.Username, user.FullName, user.Role });
            },
            cancellationToken);

    /// <summary>Xoá hẳn tài khoản đã xoá đủ 30 ngày: chỉ còn họ tên cho đơn, phiếu cũ.</summary>
    public Task PurgeExpiredAsync(CancellationToken cancellationToken) =>
        users.PurgeDeletedAsync(timeProvider.GetUtcNow() - User.TrashRetention, cancellationToken);
}

public sealed record DeletedUser(
    long Id, string Username, string FullName, UserRole Role, DateTimeOffset DeletedAt, string DeletedByName, DateTimeOffset RestorableUntil);
