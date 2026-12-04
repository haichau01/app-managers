using AppManagers.Host.Commands;
using AppManagers.Infrastructure.Persistence;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AppManagers.IntegrationTests.Persistence;

/// <summary>
/// Transaction thật trên PostgreSQL, bằng tài khoản ít quyền của app (mục 5 thiết kế source base).
/// Mỗi test tăng một bộ đếm riêng để các test không ảnh hưởng nhau.
/// </summary>
public sealed class UnitOfWorkTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string DeadlockDetected = "40P01";

    private readonly AppServices _services = new(database, services => services.AddSingleton<ICurrentUser>(new AdminCurrentUser()));

    [Fact]
    public async Task CommitsWhenWorkSucceeds()
    {
        var before = await ReadCounterAsync("DH");

        await RunAsync(async (unitOfWork, dbContext) =>
            await unitOfWork.RunInTransactionAsync(async cancellationToken =>
            {
                await IncrementCounterAsync(dbContext, "DH", cancellationToken);
                return true;
            }, TestContext.Current.CancellationToken));

        Assert.Equal(before + 1, await ReadCounterAsync("DH"));
    }

    [Fact]
    public async Task SavesNothingWhenWorkThrows()
    {
        var before = await ReadCounterAsync("HD");

        await RunAsync(async (unitOfWork, dbContext) =>
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                unitOfWork.RunInTransactionAsync<bool>(async cancellationToken =>
                {
                    await IncrementCounterAsync(dbContext, "HD", cancellationToken);
                    throw new InvalidOperationException("Quy tắc nghiệp vụ không đạt");
                }, TestContext.Current.CancellationToken)));

        Assert.Equal(before, await ReadCounterAsync("HD"));
    }

    [Fact]
    public async Task RejectsNestedTransaction()
    {
        await RunAsync(async (unitOfWork, _) =>
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                unitOfWork.RunInTransactionAsync(
                    cancellationToken => unitOfWork.RunInTransactionAsync(_ => Task.FromResult(true), cancellationToken),
                    TestContext.Current.CancellationToken)));
    }

    /// <summary>
    /// Hai việc khoá hai dòng theo thứ tự ngược nhau. PostgreSQL huỷ một việc vì deadlock; việc đó chạy lại và qua.
    /// </summary>
    [Fact]
    public async Task RetriesWorkThatHitsADeadlock()
    {
        var spBefore = await ReadCounterAsync("SP");
        var ptBefore = await ReadCounterAsync("PT");
        var firstHoldsSp = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondHoldsPt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = 0;
        var logEntityId = Random.Shared.NextInt64(1, long.MaxValue);

        Task<bool> IncrementBothAsync(string firstPrefix, string secondPrefix, TaskCompletionSource holdingFirst, TaskCompletionSource otherHolding) =>
            _services.RunAsync(services =>
                services.GetRequiredService<IUnitOfWork>().RunInTransactionAsync(async cancellationToken =>
                {
                    var dbContext = services.GetRequiredService<AppDbContext>();
                    Interlocked.Increment(ref attempts);
                    // Entity thêm trước chỗ deadlock: lần chạy lại không được ghi nó hai lần
                    services.GetRequiredService<IAuditLogger>().Log("TEST", "counters", logEntityId, null, null);
                    await IncrementCounterAsync(dbContext, firstPrefix, cancellationToken);

                    // Chỉ lần chạy đầu chờ việc kia, để chắc chắn hai việc giữ khoá chéo nhau; lần chạy lại thì không chờ
                    if (holdingFirst.TrySetResult())
                    {
                        await otherHolding.Task.WaitAsync(cancellationToken);
                    }

                    await IncrementCounterAsync(dbContext, secondPrefix, cancellationToken);
                    return true;
                }, TestContext.Current.CancellationToken));

        await Task.WhenAll(
            IncrementBothAsync("SP", "PT", firstHoldsSp, secondHoldsPt),
            IncrementBothAsync("PT", "SP", secondHoldsPt, firstHoldsSp));

        // Hai lần chạy đầu cộng một lần chạy lại của việc bị huỷ
        Assert.Equal(3, attempts);
        Assert.Equal(spBefore + 2, await ReadCounterAsync("SP"));
        Assert.Equal(ptBefore + 2, await ReadCounterAsync("PT"));
        Assert.Equal(2, await CountLogsAsync(logEntityId));
    }

    [Fact]
    public async Task GivesUpAfterThreeDeadlocks()
    {
        var attempts = 0;

        await RunAsync(async (unitOfWork, _) =>
            await Assert.ThrowsAsync<PostgresException>(() =>
                unitOfWork.RunInTransactionAsync<bool>(_ =>
                {
                    attempts++;
                    throw new PostgresException("deadlock detected", "ERROR", "ERROR", DeadlockDetected);
                }, TestContext.Current.CancellationToken)));

        Assert.Equal(3, attempts);
    }

    // Lỗi khác deadlock có thể đã ghi một phần ra ngoài (ví dụ mất kết nối lúc commit), nên không chạy lại
    [Fact]
    public async Task DoesNotRetryOtherErrors()
    {
        var attempts = 0;

        await RunAsync(async (unitOfWork, _) =>
            await Assert.ThrowsAsync<PostgresException>(() =>
                unitOfWork.RunInTransactionAsync<bool>(_ =>
                {
                    attempts++;
                    throw new PostgresException("unique violation", "ERROR", "ERROR", "23505");
                }, TestContext.Current.CancellationToken)));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task RejectsChangesMadeBeforeTheTransaction()
    {
        await _services.RunAsync(async services =>
        {
            services.GetRequiredService<IAuditLogger>().Log("TEST", "counters", 1, null, null);

            return await Assert.ThrowsAsync<InvalidOperationException>(() =>
                services.GetRequiredService<IUnitOfWork>().RunInTransactionAsync(
                    _ => Task.FromResult(true),
                    TestContext.Current.CancellationToken));
        });
    }

    [Fact]
    public async Task SavingOutsideATransactionIsRejected()
    {
        await RunAsync(async (unitOfWork, _) =>
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken)));
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private Task<TResult> RunAsync<TResult>(Func<IUnitOfWork, AppDbContext, Task<TResult>> test) =>
        _services.RunAsync(services => test(
            services.GetRequiredService<IUnitOfWork>(),
            services.GetRequiredService<AppDbContext>()));

    private static Task<int> IncrementCounterAsync(AppDbContext dbContext, string prefix, CancellationToken cancellationToken) =>
        dbContext.Database.ExecuteSqlAsync(
            $"UPDATE counters SET last_value = last_value + 1 WHERE prefix = {prefix}",
            cancellationToken);

    private Task<int> CountLogsAsync(long entityId) =>
        _services.RunAsync(services => services.GetRequiredService<AppDbContext>().Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM audit_logs WHERE entity_id = {entityId}")
            .SingleAsync(TestContext.Current.CancellationToken));

    private async Task<long> ReadCounterAsync(string prefix)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT last_value FROM counters WHERE prefix = @prefix", connection);
        command.Parameters.AddWithValue("prefix", prefix);
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }
}
