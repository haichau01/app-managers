using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Auth;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<bool> AnyAsync(CancellationToken cancellationToken) => dbContext.Set<User>().AnyAsync(cancellationToken);

    public Task<User?> FindByUsernameForUpdateAsync(string normalizedUsername, CancellationToken cancellationToken)
    {
        EnsureInTransaction();

        // FOR NO KEY UPDATE: không chặn việc kiểm tra khoá ngoại khi máy khác ghi nhật ký của người này (mục 5)
        return dbContext.Set<User>()
            .FromSql($"SELECT * FROM users WHERE username = {normalizedUsername} FOR NO KEY UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<User?> FindByIdForUpdateAsync(long userId, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        return dbContext.Set<User>()
            .FromSql($"SELECT * FROM users WHERE id = {userId} FOR NO KEY UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
    }

    public void Add(User user) => dbContext.Set<User>().Add(user);

    // Khoá ngoài transaction thì mở ngay sau câu lệnh, không chặn được việc ghi song song
    private void EnsureInTransaction()
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khoá người dùng phải nằm trong RunInTransactionAsync.");
        }
    }
}
