using System.Text.Json;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Records;

internal sealed class AuditLogQueries(AppDbContext dbContext) : IAuditLogQueries
{
    public async Task<IReadOnlyList<AuditLogEntry>> ListAsync(
        DateTimeOffset? fromInclusive,
        DateTimeOffset? toExclusive,
        long? userId,
        AuditLogSearch? search,
        long? beforeId,
        int take,
        CancellationToken cancellationToken)
    {
        var logs = ShopAuditLogs.Of(dbContext);
        if (fromInclusive is { } from)
        {
            logs = logs.Where(log => log.CreatedAt >= from);
        }

        if (toExclusive is { } to)
        {
            logs = logs.Where(log => log.CreatedAt < to);
        }

        if (userId is { } id)
        {
            logs = logs.Where(log => log.UserId == id);
        }

        if (search is not null)
        {
            logs = logs.Where(log =>
                search.Actions.Contains(log.Action)
                || AuditLogSearchSql.ShownValues(log.OldValues, log.NewValues).Contains(search.Text)
                // Người làm, và người bị tác động khi dòng nói về tài khoản
                || dbContext.Set<User>().Any(user =>
                    (user.Id == log.UserId || (log.EntityType == UserAudit.UsersTable && user.Id == log.EntityId))
                    && AuditLogSearchSql.Unaccented(user.LastName + " " + user.FirstName).Contains(search.Text)));
        }

        if (beforeId is { } before)
        {
            logs = logs.Where(log => log.Id < before);
        }

        var rows = await logs
            .OrderByDescending(log => log.Id)
            .Take(take)
            .GroupJoin(dbContext.Set<User>(), log => log.UserId, user => (long?)user.Id, (log, users) => new { log, users })
            .SelectMany(joined => joined.users.DefaultIfEmpty(), (joined, user) => new
            {
                joined.log,
                UserLastName = user == null ? null : user.LastName,
                UserFirstName = user == null ? null : user.FirstName,
            })
            .OrderByDescending(row => row.log.Id)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new AuditLogEntry(
                row.log.Id,
                row.log.CreatedAt,
                row.log.ActorType,
                row.log.UserId,
                row.UserFirstName is null ? null : User.ComposeFullName(row.UserLastName, row.UserFirstName),
                row.log.Action,
                row.log.EntityType,
                row.log.EntityId,
                row.log.OldValues,
                row.log.NewValues))
            .ToList();
    }

    // Lọc theo created_at trước để dùng chỉ mục; người gọi chỉ hỏi trong vài ngày gần đây
    public Task<bool> ExistsAfterAsync(string action, DateTimeOffset after, CancellationToken cancellationToken) =>
        dbContext.Set<AuditLog>().AnyAsync(log => log.CreatedAt > after && log.Action == action, cancellationToken);

    public Task<bool> ExistsWithNewValueAsync(
        IReadOnlyList<string> actions, string field, string value, CancellationToken cancellationToken)
    {
        var expected = JsonSerializer.Serialize(new Dictionary<string, string> { [field] = value });
        return dbContext.Set<AuditLog>().AnyAsync(
            log => actions.Contains(log.Action) && log.NewValues != null && EF.Functions.JsonContains(log.NewValues, expected), cancellationToken);
    }

    public async Task<LatestAuditLog?> FindLatestAsync(string action, CancellationToken cancellationToken)
    {
        var latest = await (
            from log in dbContext.Set<AuditLog>().AsNoTracking()
            where log.Action == action
            join user in dbContext.Set<User>() on log.UserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            // Không theo id: nạp bản sao lưu có thể cấp id mới cho dòng cũ (mục 4.11, quy tắc 5)
            orderby log.CreatedAt descending
            select new { log.CreatedAt, LastName = user == null ? null : user.LastName, FirstName = user == null ? null : user.FirstName })
            .FirstOrDefaultAsync(cancellationToken);

        return latest is null
            ? null
            : new LatestAuditLog(latest.CreatedAt, latest.FirstName is null ? null : User.ComposeFullName(latest.LastName, latest.FirstName));
    }
}
