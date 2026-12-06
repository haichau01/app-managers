using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AppDbContext = AppManagers.Infrastructure.Persistence.AppDbContext;

namespace AppManagers.IntegrationTests.Persistence;

/// <summary>Khoá hình thức thanh toán: thanh toán và sửa hình thức chờ nhau; các lần thanh toán không chờ nhau (M20).</summary>
public sealed class CarWashRowLocksTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    // Chỉ để test không treo mãi khi có lỗi; máy chậm vẫn qua
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    private readonly AppServices _services = new(database);

    [Fact]
    public async Task ChangingAPaymentMethodWaitsForCheckoutsUsingIt()
    {
        var methodId = await InsertPaymentMethodAsync();
        var checkoutHoldsLock = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCheckout = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var checkout = RunInTransactionAsync(async (locks, cancellationToken) =>
        {
            await locks.LockPaymentMethodsForUseAsync([methodId], cancellationToken);
            checkoutHoldsLock.SetResult();
            await releaseCheckout.Task.WaitAsync(cancellationToken);
        });
        await checkoutHoldsLock.Task.WaitAsync(TestContext.Current.CancellationToken);

        var change = RunInTransactionAsync((locks, cancellationToken) => locks.LockPaymentMethodForChangeAsync(methodId, cancellationToken));
        await WaitUntilALockIsAwaitedAsync();
        var changeWaited = !change.IsCompleted;

        releaseCheckout.SetResult();
        await Task.WhenAll(checkout, change);

        Assert.True(changeWaited);
    }

    [Fact]
    public async Task CheckoutsUsingTheSamePaymentMethodDoNotWait()
    {
        var methodId = await InsertPaymentMethodAsync();
        var firstHoldsLock = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = RunInTransactionAsync(async (locks, cancellationToken) =>
        {
            await locks.LockPaymentMethodsForUseAsync([methodId], cancellationToken);
            firstHoldsLock.SetResult();
            await releaseFirst.Task.WaitAsync(cancellationToken);
        });
        await firstHoldsLock.Task.WaitAsync(TestContext.Current.CancellationToken);

        // Lần đầu chỉ được thả sau khi lần hai xong, nên lần hai xong được tức là nó không chờ
        await RunInTransactionAsync((locks, cancellationToken) => locks.LockPaymentMethodsForUseAsync([methodId], cancellationToken))
            .WaitAsync(GiveUpAfter, TestContext.Current.CancellationToken);

        releaseFirst.SetResult();
        await first;
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private async Task<long> InsertPaymentMethodAsync()
    {
        var name = $"Ví {Guid.NewGuid():N}";
        var ids = await _services.RunAsync(services => services.GetRequiredService<AppDbContext>().Database
            .SqlQuery<long>($"""
                INSERT INTO payment_methods (name, kind, default_fund_id, sort_order, is_active, created_at, updated_at)
                VALUES ({name}, 'BANK_TRANSFER', NULL, 99, true, now(), now())
                RETURNING id AS "Value"
                """)
            .ToListAsync(TestContext.Current.CancellationToken));
        return ids.Single();
    }

    // Chờ tới khi PostgreSQL thấy một khoá đang đợi trong cơ sở dữ liệu của test; không đoán bằng thời gian
    private async Task WaitUntilALockIsAwaitedAsync()
    {
        using var giveUp = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        giveUp.CancelAfter(GiveUpAfter);
        while (await CountAwaitedLocksAsync(giveUp.Token) == 0)
        {
            await Task.Delay(PollInterval, giveUp.Token);
        }
    }

    private Task<int> CountAwaitedLocksAsync(CancellationToken cancellationToken) =>
        _services.RunAsync(services => services.GetRequiredService<AppDbContext>().Database
            .SqlQuery<int>($"""
                SELECT count(*)::int AS "Value" FROM pg_locks
                WHERE NOT granted AND pid IN (SELECT pid FROM pg_stat_activity WHERE datname = current_database())
                """)
            .SingleAsync(cancellationToken));

    private Task<bool> RunInTransactionAsync(Func<ICarWashRowLocks, CancellationToken, Task> work) =>
        _services.RunAsync(services =>
            services.GetRequiredService<IUnitOfWork>().RunInTransactionAsync(
                async cancellationToken =>
                {
                    await work(services.GetRequiredService<ICarWashRowLocks>(), cancellationToken);
                    return true;
                },
                TestContext.Current.CancellationToken));
}
