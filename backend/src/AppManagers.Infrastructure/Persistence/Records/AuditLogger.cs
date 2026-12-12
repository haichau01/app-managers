using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;

namespace AppManagers.Infrastructure.Persistence.Records;

internal sealed class AuditLogger(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider timeProvider) : IAuditLogger
{
    public void Log(string action, string entityType, long entityId, object? oldValues, object? newValues) =>
        Add(currentUser.ActorType, currentUser.UserId, action, entityType, entityId, oldValues, newValues);

    public void LogByUser(long userId, string action, string entityType, long entityId, object? oldValues, object? newValues) =>
        Add(ActorType.User, userId, action, entityType, entityId, oldValues, newValues);

    public void LogBySystem(string action, string entityType, long entityId, object? oldValues, object? newValues) =>
        Add(ActorType.System, null, action, entityType, entityId, oldValues, newValues);

    private void Add(
        ActorType actorType,
        long? userId,
        string action,
        string entityType,
        long entityId,
        object? oldValues,
        object? newValues)
    {
        var auditLog = AuditLog.Create(
            actorType,
            userId,
            action,
            entityType,
            entityId,
            AuditJson.From(oldValues),
            AuditJson.From(newValues),
            timeProvider.GetUtcNow());

        dbContext.Set<AuditLog>().Add(auditLog);
    }
}
