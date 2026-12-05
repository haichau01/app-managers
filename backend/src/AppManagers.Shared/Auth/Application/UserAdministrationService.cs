using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Chủ tiệm thêm, sửa, khoá, mở khoá người dùng (F37, M20). Đặt lại mật khẩu ở <see cref="PasswordService"/>.</summary>
public sealed class UserAdministrationService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IUserRepository users,
    IUserSessionRepository sessions,
    IPasswordHasher passwordHasher,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public const string UsernameTakenCode = "USERNAME_TAKEN";
    public const string LastOwnerCode = "LAST_OWNER";
    public const string CannotChangeSelfCode = "CANNOT_CHANGE_SELF";

    // Tên việc ghi nhật ký (.claude/glossary.md)
    private const string CreateUserAction = "CREATE_USER";
    private const string UpdateUserAction = "UPDATE_USER";
    private const string LockUserAction = "LOCK_USER";
    private const string UnlockUserAction = "UNLOCK_USER";
    private const string UsersTable = "users";

    // Không phải mã chống trùng của người dùng: dùng chung cơ chế khoá đó để hai lần thêm cùng một tên đăng nhập
    // chạy lần lượt, lần sau thấy tên đã có và nhận câu báo rõ ràng thay vì lỗi ràng buộc
    private const string UsernameLockScope = "users.username";

    public Task<IReadOnlyList<UserSummary>> ListAsync(CancellationToken cancellationToken) => users.ListAsync(cancellationToken);

    /// <returns>Id của người dùng mới.</returns>
    public Task<long> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        // Kiểm tra trước khi băm: sau khi băm không biết mật khẩu dài bao nhiêu
        User.EnsurePasswordAllowed(request.Password);
        var passwordHash = passwordHasher.Hash(request.Password);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Tạo entity trước: tên sai thì báo lỗi đó, không báo "đã có"
                var user = User.Create(request.Username, request.LastName, request.FirstName, passwordHash, request.Role, timeProvider.GetUtcNow());

                await rowLocks.LockIdempotencyKeyAsync(UsernameLockScope, user.Username, transactionToken);
                if (await users.UsernameExistsAsync(user.Username, transactionToken))
                {
                    throw new BusinessRuleException(BusinessRuleKind.Conflict, UsernameTakenCode, "Tên đăng nhập này đã có người dùng.");
                }

                users.Add(user);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(CreateUserAction, UsersTable, user.Id, null, new { user.Username, user.LastName, user.FirstName, user.Role });
                return user.Id;
            },
            cancellationToken);
    }

    public Task UpdateAsync(long actorUserId, long userId, UpdateUserRequest request, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (user, activeOwnerCount) = await LockUserAndActiveOwnersAsync(userId, transactionToken);

                // T29: tự hạ mình là mất quyền vào Cài đặt ngay; sửa họ tên của mình thì được
                if (user.Id == actorUserId && request.Role != user.Role)
                {
                    throw CannotChangeSelf();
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
                    auditLogger.Log(UpdateUserAction, UsersTable, user.Id, changes.OldValues, changes.NewValues);
                }
            },
            cancellationToken);

    /// <summary>F37: người bị khoá bị đăng xuất ngay và không đăng nhập lại được.</summary>
    public Task LockAsync(long actorUserId, long userId, CancellationToken cancellationToken)
    {
        // T29: tự khoá là tự đăng xuất, không vào lại được
        if (userId == actorUserId)
        {
            throw CannotChangeSelf();
        }

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (user, activeOwnerCount) = await LockUserAndActiveOwnersAsync(userId, transactionToken);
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
                auditLogger.Log(LockUserAction, UsersTable, user.Id, new { Status = UserStatus.Active }, new { user.Status });
            },
            cancellationToken);
    }

    public Task UnlockAsync(long userId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var user = await users.FindByIdForUpdateAsync(userId, transactionToken) ?? throw UserNotFound();
                if (!user.IsLockedByOwner)
                {
                    return;
                }

                user.Unlock(timeProvider.GetUtcNow());
                auditLogger.Log(UnlockUserAction, UsersTable, user.Id, new { Status = UserStatus.Locked }, new { user.Status });
            },
            cancellationToken);

    internal static BusinessRuleException CannotChangeSelf() =>
        new(BusinessRuleKind.Forbidden, CannotChangeSelfCode, "Không tự khoá, tự đổi vai trò hay tự đặt lại mật khẩu của mình. Nhờ chủ tiệm khác làm.");

    internal static BusinessRuleException UserNotFound() =>
        new(BusinessRuleKind.NotFound, PasswordService.UserNotFoundCode, "Không có người dùng này.");

    private async Task<(User User, int ActiveOwnerCount)> LockUserAndActiveOwnersAsync(long userId, CancellationToken cancellationToken)
    {
        var lockedUsers = await users.FindWithActiveOwnersForUpdateAsync(userId, cancellationToken);
        var user = lockedUsers.SingleOrDefault(candidate => candidate.Id == userId) ?? throw UserNotFound();
        return (user, lockedUsers.Count(candidate => candidate.IsActiveOwner));
    }

    private static void EnsureAnotherActiveOwner(int activeOwnerCount, string message)
    {
        // Người đang bị đổi là một trong số chủ tiệm đang hoạt động; phải còn ít nhất một người khác
        if (activeOwnerCount <= 1)
        {
            throw new BusinessRuleException(BusinessRuleKind.Conflict, LastOwnerCode, message);
        }
    }
}
