using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Auth;

internal sealed class UserSessionRepository(AppDbContext dbContext) : IUserSessionRepository
{
    public void Add(UserSession session) => dbContext.Set<UserSession>().Add(session);

    public Task<OpenSession?> FindOpenByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.Set<UserSession>()
            .Where(session => session.TokenHash == tokenHash && session.EndedAt == null)
            .Join(
                dbContext.Set<User>(),
                session => session.UserId,
                user => user.Id,
                (session, user) => new OpenSession(session.Id, session.LastUsedAt, user.Id, user.LastName, user.FirstName, user.Role, user.Status))
            .SingleOrDefaultAsync(cancellationToken);

    public Task TouchAsync(long sessionId, DateTimeOffset now, CancellationToken cancellationToken) =>
        dbContext.Set<UserSession>()
            .Where(session => session.Id == sessionId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(session => session.LastUsedAt, now).SetProperty(session => session.UpdatedAt, now),
                cancellationToken);

    public Task EndAsync(long sessionId, DateTimeOffset now, CancellationToken cancellationToken) =>
        EndOpenAsync(dbContext.Set<UserSession>().Where(session => session.Id == sessionId), now, cancellationToken);

    public Task EndAllOpenOfUserAsync(long userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        EndOpenAsync(dbContext.Set<UserSession>().Where(session => session.UserId == userId), now, cancellationToken);

    public Task EndOpenOnDeviceAsync(long deviceId, DateTimeOffset now, CancellationToken cancellationToken) =>
        EndOpenAsync(dbContext.Set<UserSession>().Where(session => session.DeviceId == deviceId), now, cancellationToken);

    public async Task<IReadOnlyList<string>> ListUsernamesWithOpenSessionsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var usedSince = now - UserSession.IdleLimit;
        return await dbContext.Set<UserSession>()
            .Where(session => session.EndedAt == null && session.LastUsedAt > usedSince)
            .Join(dbContext.Set<User>(), session => session.UserId, user => user.Id, (_, user) => user.Username)
            .Distinct()
            .OrderBy(username => username)
            .ToListAsync(cancellationToken);
    }

    // Một câu UPDATE chạy ngay (trong transaction nếu đang mở), trước khi thêm phiên mới vào chỉ mục "mỗi máy một phiên mở"
    private static Task<int> EndOpenAsync(IQueryable<UserSession> sessions, DateTimeOffset now, CancellationToken cancellationToken) =>
        sessions
            .Where(session => session.EndedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(session => session.EndedAt, now).SetProperty(session => session.UpdatedAt, now),
                cancellationToken);
}
