using AppManagers.Infrastructure.Backup;
using AppManagers.IntegrationTests.Database;
using AppManagers.IntegrationTests.Persistence;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Backup;

/// <summary>Bảng thêm sau không được sót khỏi bản sao lưu mà không ai biết (mục 16.5).</summary>
public sealed class BackupCoverageTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>
{
    // BackupWriter tự chia các bảng này cho từng phần
    private static readonly Type[] SplitBetweenModules = [typeof(ShopSettings), typeof(User), typeof(Counter), typeof(AuditLog)];

    // Mục 4.11: file không có phiên đăng nhập
    private static readonly Type[] LeftOut = [typeof(UserSession)];

    [Fact]
    public async Task EveryTableIsInExactlyOneModuleOrLeftOutOnPurpose()
    {
        await using var app = new AppServices(database);
        var (allTables, listedTables) = await app.RunAsync(services => Task.FromResult((
            services.GetRequiredService<AppDbContext>().Model.GetEntityTypes().Select(entityType => entityType.ClrType).ToList(),
            services.GetServices<BackupModuleData>().SelectMany(data => data.EntityTypes).Concat(SplitBetweenModules).Concat(LeftOut).ToList())));

        Assert.Equal(Sorted(allTables), Sorted(listedTables));
    }

    private static IEnumerable<string?> Sorted(IEnumerable<Type> types) => types.Select(type => type.FullName).Order(StringComparer.Ordinal);
}
