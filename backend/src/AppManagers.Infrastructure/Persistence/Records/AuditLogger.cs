using System.Text.Json;
using System.Text.Json.Serialization;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;

namespace AppManagers.Infrastructure.Persistence.Records;

internal sealed class AuditLogger(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider timeProvider) : IAuditLogger
{
    // Tên trường JSON giống API (camelCase); enum ghi bằng chữ như trong cơ sở dữ liệu (OWNER, BANK_TRANSFER), không ghi số
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper) },
    };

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
            ToJson(oldValues),
            ToJson(newValues),
            timeProvider.GetUtcNow());

        dbContext.Set<AuditLog>().Add(auditLog);
    }

    private static string? ToJson(object? values) =>
        values is null ? null : JsonSerializer.Serialize(values, JsonOptions);
}
