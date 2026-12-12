using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Persistence.Records;
using AppManagers.Shared.Abstractions;
using Rental.Application.Abstractions;
using Rental.Domain.Records;

namespace Rental.Infrastructure;

internal sealed class RentalAuditLogger(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider timeProvider) : IRentalAuditLogger
{
    public void Log(long propertyId, string action, string entityType, long entityId, object? oldValues, object? newValues)
    {
        var userId = currentUser.UserId ?? throw new InvalidOperationException("Nhật ký phòng trọ chỉ ghi việc của người đang đăng nhập.");
        dbContext.Add(RentalAuditLog.Create(
            propertyId, userId, action, entityType, entityId, AuditJson.From(oldValues), AuditJson.From(newValues), timeProvider.GetUtcNow()));
    }
}
