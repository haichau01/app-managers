using System.Text.Json;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;

namespace AppManagers.Infrastructure.Persistence.Records;

internal sealed class AuditLogger(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider timeProvider) : IAuditLogger
{
    // Tên trường JSON giống API (camelCase), để màn nhật ký đọc cùng một kiểu tên
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Log(string action, string entityType, long entityId, object? oldValues, object? newValues)
    {
        var auditLog = AuditLog.Create(
            currentUser.ActorType,
            currentUser.UserId,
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
