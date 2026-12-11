using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Auth;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<bool> AnyAsync(CancellationToken cancellationToken) => dbContext.Set<User>().AnyAsync(cancellationToken);

    public Task<bool> AnyWithRoleAsync(UserRole role, CancellationToken cancellationToken) =>
        dbContext.Set<User>().AnyAsync(user => user.Role == role, cancellationToken);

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

    public async Task<IReadOnlyList<User>> FindForAdministrationAsync(long actorUserId, long userId, CancellationToken cancellationToken)
    {
        EnsureInTransaction();

        // Giá trị lưu trong cơ sở dữ liệu lấy từ enum, cùng cách với cấu hình EF, không viết tay chuỗi
        var ownerRole = EnumDatabaseValues.From(UserRole.Owner);
        var activeStatus = EnumDatabaseValues.From(UserStatus.Active);

        // ORDER BY id: khoá theo thứ tự id (bậc 7) để hai lần gọi cùng lúc không chờ vòng nhau.
        // Dòng vừa bị lần trước khoá xong được PostgreSQL kiểm tra lại điều kiện, nên chủ tiệm vừa bị khoá không còn được đếm
        return await dbContext.Set<User>()
            .FromSql($"""
                SELECT * FROM users
                WHERE id IN ({actorUserId}, {userId}) OR (role = {ownerRole} AND status = {activeStatus})
                ORDER BY id
                FOR NO KEY UPDATE
                """)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> UsernameExistsAsync(string normalizedUsername, CancellationToken cancellationToken) =>
        dbContext.Set<User>().AnyAsync(user => user.Username == normalizedUsername, cancellationToken);

    public async Task<IReadOnlyList<UserSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Set<User>()
            .AsNoTracking()
            .OrderBy(user => user.Id)
            .Select(user => new { user.Id, user.Username, user.LastName, user.FirstName, user.Role, user.Status })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new UserSummary(row.Id, row.Username, row.LastName, row.FirstName, User.ComposeFullName(row.LastName, row.FirstName), row.Role, row.Status))
            .ToList();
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
