using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Records;

/// <summary>Phần nhật ký chung thuộc rửa xe: xem ở M20 và nằm trong bản sao lưu rửa xe.</summary>
internal static class ShopAuditLogs
{
    // Trang quản trị rửa xe không lẫn việc của phòng trọ (mục 17.2). Việc của cấp cao nhất ở rửa xe vẫn hiện
    public static IQueryable<AuditLog> Of(AppDbContext dbContext)
    {
        var propertyManagerIds = dbContext.Set<User>()
            .Where(user => user.Role == UserRole.PropertyManager)
            .Select(user => user.Id);
        var accountsOutsideShopIds = dbContext.Set<User>()
            .Where(user => user.Role == UserRole.PropertyManager || user.Role == UserRole.SuperAdmin)
            .Select(user => user.Id);

        return dbContext.Set<AuditLog>().AsNoTracking()
            .Where(log => log.UserId == null || !propertyManagerIds.Contains(log.UserId.Value))
            .Where(log => log.EntityType != UserAudit.UsersTable || !accountsOutsideShopIds.Contains(log.EntityId));
    }
}
