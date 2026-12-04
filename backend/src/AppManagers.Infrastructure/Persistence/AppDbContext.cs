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

        DatabaseNaming.Apply(modelBuilder.Model);
    }
}
