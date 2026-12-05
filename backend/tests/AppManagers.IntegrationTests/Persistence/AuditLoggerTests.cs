using AppManagers.Host.Commands;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AppDbContext = AppManagers.Infrastructure.Persistence.AppDbContext;

namespace AppManagers.IntegrationTests.Persistence;

public sealed class AuditLoggerTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 1, 0, 0, TimeSpan.Zero);

    private readonly AppServices _services = new(database, services => services
        .AddSingleton<ICurrentUser>(new AdminCurrentUser())
        .AddSingleton<TimeProvider>(new FixedTimeProvider(Now)));

    [Fact]
    public async Task SavesLogWithActorTimeAndJsonValues()
    {
        var entityId = Random.Shared.NextInt64(1, long.MaxValue);

        await RunInTransactionAsync(auditLogger =>
            auditLogger.Log("RESET_PASSWORD", "users", entityId, new { FailedLoginCount = 5 }, new { FailedLoginCount = 0 }));

        var saved = await FindLogAsync(entityId);
        Assert.NotNull(saved);
        Assert.Equal(ActorType.Admin, saved.ActorType);
        Assert.Null(saved.UserId);
        Assert.Equal(Now, saved.CreatedAt);
        Assert.Equal("""{"failedLoginCount": 5}""", saved.OldValues);
        Assert.Equal("""{"failedLoginCount": 0}""", saved.NewValues);
    }

    // Thay đổi bị huỷ thì nhật ký của nó cũng không còn
    [Fact]
    public async Task DiscardsLogWhenTransactionFails()
    {
        var entityId = Random.Shared.NextInt64(1, long.MaxValue);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            RunInTransactionAsync(auditLogger =>
            {
                auditLogger.Log("RESET_PASSWORD", "users", entityId, null, null);
                throw new InvalidOperationException("Việc ghi thất bại");
            }));

        Assert.Null(await FindLogAsync(entityId));
    }

    // Bảng nhật ký không sửa xoá được: lỡ ghi cả entity người dùng thì mã băm không được nằm lại đó (mục 11.3)
    [Fact]
    public async Task NeverSavesPasswordHash()
    {
        var entityId = Random.Shared.NextInt64(1, long.MaxValue);
        var user = User.CreateOwner("chutiem", lastName: "Chủ", firstName: "Tiệm", "MA-BAM-BI-MAT", Now);

        await RunInTransactionAsync(auditLogger => auditLogger.Log("CREATE_USER", "users", entityId, null, user));

        var saved = await FindLogAsync(entityId);
        Assert.NotNull(saved);
        Assert.Contains("chutiem", saved.NewValues, StringComparison.Ordinal);
        Assert.DoesNotContain("MA-BAM-BI-MAT", saved.NewValues, StringComparison.Ordinal);
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private Task<bool> RunInTransactionAsync(Action<IAuditLogger> work) =>
        _services.RunAsync(services =>
            services.GetRequiredService<IUnitOfWork>().RunInTransactionAsync(
                _ =>
                {
                    work(services.GetRequiredService<IAuditLogger>());
                    return Task.FromResult(true);
                },
                TestContext.Current.CancellationToken));

    private Task<AuditLog?> FindLogAsync(long entityId) =>
        _services.RunAsync(services => services.GetRequiredService<AppDbContext>()
            .Set<AuditLog>()
            .AsNoTracking()
            .SingleOrDefaultAsync(log => log.EntityId == entityId, TestContext.Current.CancellationToken));

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
