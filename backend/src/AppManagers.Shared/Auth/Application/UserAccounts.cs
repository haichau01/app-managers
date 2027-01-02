using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Cách làm <see cref="IUserAccounts"/> trên bảng người dùng chung.</summary>
public sealed class UserAccounts(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IUserRepository users,
    IUserSessionRepository sessions,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider) : IUserAccounts
{
    public async Task<long> CreateAsync(NewUserAccount account, CancellationToken cancellationToken)
    {
        // Kiểm tra trước khi băm: sau khi băm không biết mật khẩu dài bao nhiêu
        User.EnsurePasswordAllowed(account.Password);
        var user = User.Create(
            account.Username, account.LastName, account.FirstName, passwordHasher.Hash(account.Password), account.Role, timeProvider.GetUtcNow());

        await UsernameReservation.ReserveAsync(rowLocks, users, user.Username, cancellationToken);
        users.Add(user);

        // Lưu để có id cho dữ liệu của module
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return user.Id;
    }

    public async Task<UserAccount?> FindForUpdateAsync(long userId, CancellationToken cancellationToken) =>
        await users.FindByIdForUpdateAsync(userId, cancellationToken) is { DeletedAt: null } user
            ? new UserAccount(user.Id, user.Username, user.FullName, user.Role, user.Status)
            : null;

    public async Task<string> RenameAsync(long userId, string? lastName, string firstName, CancellationToken cancellationToken)
    {
        var user = await GetForUpdateAsync(userId, cancellationToken);
        user.Update(lastName, firstName, user.Role, timeProvider.GetUtcNow());
        return user.FullName;
    }

    public async Task LockAsync(long userId, CancellationToken cancellationToken)
    {
        (await GetForUpdateAsync(userId, cancellationToken)).Lock(timeProvider.GetUtcNow());
        await EndAllOpenSessionsAsync(userId, cancellationToken);
    }

    public async Task UnlockAsync(long userId, CancellationToken cancellationToken) =>
        (await GetForUpdateAsync(userId, cancellationToken)).Unlock(timeProvider.GetUtcNow());

    public async Task ResetPasswordAsync(long userId, string newPassword, CancellationToken cancellationToken)
    {
        User.EnsurePasswordAllowed(newPassword);
        var user = await GetForUpdateAsync(userId, cancellationToken);
        user.ResetPassword(passwordHasher.Hash(newPassword), timeProvider.GetUtcNow());
        await EndAllOpenSessionsAsync(userId, cancellationToken);
    }

    public Task EndAllOpenSessionsAsync(long userId, CancellationToken cancellationToken) =>
        sessions.EndAllOpenOfUserAsync(userId, timeProvider.GetUtcNow(), cancellationToken);

    private async Task<User> GetForUpdateAsync(long userId, CancellationToken cancellationToken) =>
        await users.FindByIdForUpdateAsync(userId, cancellationToken) ?? throw UserErrors.UserNotFound();
}
