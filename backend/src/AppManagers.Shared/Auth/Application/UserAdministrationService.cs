using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Records;

namespace AppManagers.Shared.Auth.Application;

/// <summary>
/// Chủ tiệm, cấp cao nhất thêm, sửa, khoá, mở khoá tài khoản của tiệm (F37, M20; phạm vi ở <see cref="UserAdministrationScope"/>).
/// Đặt lại mật khẩu ở <see cref="PasswordService"/>.
/// </summary>
public sealed class UserAdministrationService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IUserRepository users,
    IUserSessionRepository sessions,
    IPasswordHasher passwordHasher,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    // Hai lần thêm cùng một tên đăng nhập chạy lần lượt: lần sau thấy tên đã có và nhận câu báo rõ ràng thay vì lỗi ràng buộc
    private const string UsernameLockScope = "users.username";

    public async Task<IReadOnlyList<UserSummary>> ListAsync(CancellationToken cancellationToken) =>
        [.. (await users.ListAsync(cancellationToken)).Where(user => UserAdministrationScope.IsCarWashAccount(user.Role))];

    /// <returns>Id của người dùng mới.</returns>
    public Task<long> CreateAsync(UserRole actorRole, CreateUserRequest request, CancellationToken cancellationToken)
    {
        if (!UserAdministrationScope.CanCreate(actorRole, request.Role))
        {
            throw UserErrors.RoleNotAllowed();
        }

        // Kiểm tra trước khi băm: sau khi băm không biết mật khẩu dài bao nhiêu
        User.EnsurePasswordAllowed(request.Password);
        var passwordHash = passwordHasher.Hash(request.Password);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Tạo entity trước: tên sai thì báo lỗi đó, không báo "đã có"
                var user = User.Create(request.Username, request.LastName, request.FirstName, passwordHash, request.Role, timeProvider.GetUtcNow());

                await rowLocks.LockNamedAsync(UsernameLockScope, user.Username, transactionToken);
                if (await users.UsernameExistsAsync(user.Username, transactionToken))
                {
                    throw UserErrors.UsernameTaken();
                }

                users.Add(user);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                UserAudit.LogCreated(auditLogger, user);
                return user.Id;
            },
            cancellationToken);
    }

    public Task UpdateAsync(long actorUserId, long userId, UpdateUserRequest request, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                if (!UserAdministrationScope.IsCarWashAccount(request.Role))
                {
                    throw UserErrors.RoleNotAllowed();
                }

                var (user, activeOwnerCount) = await UserAdministrationLocks.LockAsync(users, actorUserId, userId, transactionToken);

                // T29: tự hạ mình là mất quyền vào Cài đặt ngay; sửa họ tên của mình thì được
                if (user.Id == actorUserId && request.Role != user.Role)
                {
                    throw UserErrors.CannotChangeSelf();
                }

                if (user.IsActiveOwner && request.Role != UserRole.Owner)
                {
                    EnsureAnotherActiveOwner(activeOwnerCount, "Không đổi được vai trò của chủ tiệm cuối cùng.");
                }

                var (oldLastName, oldFirstName, oldRole) = (user.LastName, user.FirstName, user.Role);
                user.Update(request.LastName, request.FirstName, request.Role, timeProvider.GetUtcNow());

                var changes = new AuditChanges()
                    .Compare("lastName", oldLastName, user.LastName)
                    .Compare("firstName", oldFirstName, user.FirstName)
                    .Compare("role", oldRole, user.Role);
                if (!changes.IsEmpty)
                {
                    auditLogger.Log(UserAudit.UpdateUserAction, UserAudit.UsersTable, user.Id, changes.OldValues, changes.NewValues);
                }
            },
            cancellationToken);

    /// <summary>F37: người bị khoá bị đăng xuất ngay và không đăng nhập lại được.</summary>
    public Task LockAsync(long actorUserId, long userId, CancellationToken cancellationToken)
    {
        // T29: tự khoá là tự đăng xuất, không vào lại được
        if (userId == actorUserId)
        {
            throw UserErrors.CannotChangeSelf();
        }

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (user, activeOwnerCount) = await UserAdministrationLocks.LockAsync(users, actorUserId, userId, transactionToken);
                if (user.IsLockedByOwner)
                {
                    return;
                }

                if (user.IsActiveOwner)
                {
                    EnsureAnotherActiveOwner(activeOwnerCount, "Không khoá được chủ tiệm cuối cùng.");
                }

                var now = timeProvider.GetUtcNow();
                user.Lock(now);

                // Mục 9.3: khoá người dùng thì kết thúc mọi phiên của người đó, cùng transaction
                await sessions.EndAllOpenOfUserAsync(user.Id, now, transactionToken);
                auditLogger.Log(UserAudit.LockUserAction, UserAudit.UsersTable, user.Id, new { Status = UserStatus.Active }, new { user.Status });
            },
            cancellationToken);
    }

    public Task UnlockAsync(long actorUserId, long userId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (user, _) = await UserAdministrationLocks.LockAsync(users, actorUserId, userId, transactionToken);
                if (!user.IsLockedByOwner)
                {
                    return;
                }

                user.Unlock(timeProvider.GetUtcNow());
                auditLogger.Log(UserAudit.UnlockUserAction, UserAudit.UsersTable, user.Id, new { Status = UserStatus.Locked }, new { user.Status });
            },
            cancellationToken);

    private static void EnsureAnotherActiveOwner(int activeOwnerCount, string message)
    {
        // T28. Người đang bị đổi là một trong số chủ tiệm đang hoạt động; phải còn ít nhất một người khác.
        // Người thao tác đã được kiểm tra là chủ tiệm đang hoạt động khác người bị đổi, nên đây là chốt chặn thứ hai,
        // giữ lại để quy tắc vẫn đúng nếu sau này T29 hay cách kiểm tra người thao tác thay đổi
        if (activeOwnerCount <= 1)
        {
            throw UserErrors.LastOwner(message);
        }
    }
}
