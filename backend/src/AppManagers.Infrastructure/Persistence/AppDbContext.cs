using AppManagers.Infrastructure.Persistence.Records;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Một DbContext cho cả app để mọi bảng ghi được trong một transaction (mục 1 thiết kế source base).
/// Phần chung không biết module nào: mỗi module đăng ký assembly chứa cấu hình EF của mình.
/// </summary>
public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IEnumerable<EntityConfigurationAssembly> moduleConfigurations) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        foreach (var moduleConfiguration in moduleConfigurations)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(moduleConfiguration.Assembly);
        }

        AuditLogSearchSql.Register(modelBuilder);
        DatabaseCollations.Apply(modelBuilder);
        RestrictDeletes(modelBuilder);
        DatabaseNaming.Apply(modelBuilder.Model);
    }

    // Không xoá hoá đơn, phiếu đã ghi (CLAUDE.md, "Ghi dữ liệu"). Xoá bản ghi còn được trỏ tới thì
    // cơ sở dữ liệu chặn, không xoá dây chuyền (ví dụ xoá hàng hoá đã vào đơn, mục 4 thiết kế source base)
    private static void RestrictDeletes(ModelBuilder modelBuilder)
    {
        var foreignKeys = modelBuilder.Model.GetEntityTypes().SelectMany(entityType => entityType.GetForeignKeys());
        foreach (var foreignKey in foreignKeys)
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
