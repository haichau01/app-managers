using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AppDbContext = AppManagers.Infrastructure.Persistence.AppDbContext;

namespace AppManagers.IntegrationTests.Persistence;

public sealed class RowLocksTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string Scope = "test.category";

    // Cho lần gửi kia kịp tới bước tìm; ngắn để test không chậm
    private static readonly TimeSpan LetOtherSubmissionCatchUp = TimeSpan.FromMilliseconds(500);

    // Chỉ để test không treo mãi khi có lỗi; máy chậm vẫn qua
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    private readonly AppServices _services = new(database);

    [Fact]
    public async Task SecondLockOnSameKeyWaitsUntilFirstTransactionEnds()
    {
        var firstHoldsLock = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = RunInTransactionAsync(async (rowLocks, _, cancellationToken) =>
        {
            await rowLocks.LockIdempotencyKeyAsync(Scope, "same-key", cancellationToken);
            firstHoldsLock.SetResult();
            await releaseFirst.Task.WaitAsync(cancellationToken);
        });
        await firstHoldsLock.Task.WaitAsync(TestContext.Current.CancellationToken);

        var second = RunInTransactionAsync((rowLocks, _, cancellationToken) =>
            rowLocks.LockIdempotencyKeyAsync(Scope, "same-key", cancellationToken));
        await WaitUntilALockIsAwaitedAsync();
        var secondWaited = !second.IsCompleted;

        releaseFirst.SetResult();
        await Task.WhenAll(first, second);

        Assert.True(secondWaited);
    }

    [Fact]
    public async Task LocksOnDifferentKeysDoNotWait()
    {
        var firstHoldsLock = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = RunInTransactionAsync(async (rowLocks, _, cancellationToken) =>
        {
            await rowLocks.LockIdempotencyKeyAsync(Scope, "key-a", cancellationToken);
            firstHoldsLock.SetResult();
            await releaseFirst.Task.WaitAsync(cancellationToken);
        });
        await firstHoldsLock.Task.WaitAsync(TestContext.Current.CancellationToken);

        // Lần đầu chỉ được thả sau khi lần hai xong, nên lần hai xong được tức là nó không chờ
        await RunInTransactionAsync((rowLocks, _, cancellationToken) =>
            rowLocks.LockIdempotencyKeyAsync(Scope, "key-b", cancellationToken))
            .WaitAsync(GiveUpAfter, TestContext.Current.CancellationToken);

        releaseFirst.SetResult();
        await first;
    }

    /// <summary>
    /// Hai lần gửi cùng mã cùng lúc: cả hai "tìm bản đã ghi rồi mới ghi". Có khoá thì lần sau thấy bản của lần trước, chỉ ghi một lần.
    /// </summary>
    [Fact]
    public async Task ParallelSubmissionsWithSameKeyWriteOnce()
    {
        var name = $"Danh mục {Guid.NewGuid():N}";

        Task<bool> SubmitAsync() => RunInTransactionAsync(async (rowLocks, dbContext, cancellationToken) =>
        {
            await rowLocks.LockIdempotencyKeyAsync(Scope, name, cancellationToken);
            var alreadyWritten = await dbContext.Database
                .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM categories WHERE name = {name}")
                .SingleAsync(cancellationToken) > 0;
            if (alreadyWritten)
            {
                return;
            }

            // Cho lần gửi kia kịp tới bước tìm; không có khoá thì cả hai đều không thấy gì và cùng ghi
            await Task.Delay(LetOtherSubmissionCatchUp, cancellationToken);
            await dbContext.Database.ExecuteSqlAsync(
                $"INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at) VALUES ({name}, 1, false, 'CAR_WASH', now(), now())",
                cancellationToken);
        });

        await Task.WhenAll(SubmitAsync(), SubmitAsync());

        var rows = await _services.RunAsync(services => services.GetRequiredService<AppDbContext>().Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM categories WHERE name = {name}")
            .SingleAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, rows);
    }

    [Fact]
    public async Task LockingOutsideATransactionIsRejected()
    {
        await _services.RunAsync(async services =>
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                services.GetRequiredService<IRowLocks>().LockIdempotencyKeyAsync(Scope, "key", TestContext.Current.CancellationToken)));
    }

    // Chờ tới khi PostgreSQL thấy một khoá advisory đang đợi trong cơ sở dữ liệu của test; không đoán bằng thời gian
    private async Task WaitUntilALockIsAwaitedAsync()
    {
        using var giveUp = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        giveUp.CancelAfter(GiveUpAfter);
        while (await CountAwaitedAdvisoryLocksAsync(giveUp.Token) == 0)
        {
            await Task.Delay(PollInterval, giveUp.Token);
        }
    }

    private Task<int> CountAwaitedAdvisoryLocksAsync(CancellationToken cancellationToken) =>
        _services.RunAsync(services => services.GetRequiredService<AppDbContext>().Database
            .SqlQuery<int>($"""
                SELECT count(*)::int AS "Value" FROM pg_locks
                WHERE locktype = 'advisory' AND NOT granted
                  AND database = (SELECT oid FROM pg_database WHERE datname = current_database())
                """)
            .SingleAsync(cancellationToken));

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private Task<bool> RunInTransactionAsync(Func<IRowLocks, AppDbContext, CancellationToken, Task> work) =>
        _services.RunAsync(services =>
            services.GetRequiredService<IUnitOfWork>().RunInTransactionAsync(
                async cancellationToken =>
                {
                    await work(services.GetRequiredService<IRowLocks>(), services.GetRequiredService<AppDbContext>(), cancellationToken);
                    return true;
                },
                TestContext.Current.CancellationToken));
}
