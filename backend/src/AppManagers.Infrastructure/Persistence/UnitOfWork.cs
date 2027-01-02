using AppManagers.Shared.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Transaction mức Read Committed (mặc định của PostgreSQL); use case khoá trước rồi mới nạp entity.
/// Chỉ chạy lại khi deadlock; không bật EnableRetryOnFailure vì chạy lại lỗi khác có thể ghi hai lần.
/// </summary>
internal sealed partial class UnitOfWork(
    AppDbContext dbContext,
    IEnumerable<KnownConstraint> knownConstraints,
    ILogger<UnitOfWork> logger) : IUnitOfWork
{
    // Deadlock giữa hai việc ghi hiếm và tự hết khi chạy lại; quá số lần này thì báo lỗi thay vì chạy mãi
    private const int MaxAttempts = 3;

    private const string DeadlockDetected = "40P01";

    private bool _isRunning;

    private delegate Task FinishTransaction(IDbContextTransaction transaction, CancellationToken cancellationToken);

    public Task RunInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken) =>
        RunInTransactionAsync(
            async transactionToken =>
            {
                await work(transactionToken);
                return NoResult.Value;
            },
            cancellationToken);

    public Task<TResult> RunInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken cancellationToken) =>
        RunAsync(work, CommitAsync, cancellationToken);

    public Task<TResult> RunAndRollBackAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken cancellationToken) =>
        RunAsync(work, RollBackAsync, cancellationToken);

    private async Task<TResult> RunAsync<TResult>(
        Func<CancellationToken, Task<TResult>> work, FinishTransaction finish, CancellationToken cancellationToken)
    {
        // Gọi lồng nhau thì việc trong cùng không có transaction riêng, dễ hiểu nhầm là đã commit
        if (_isRunning)
        {
            throw new InvalidOperationException("Không gọi RunInTransactionAsync lồng nhau; chỉ use case ngoài cùng mở transaction.");
        }

        // Thay đổi làm trước khi mở transaction sẽ bị bỏ khi chạy lại vì deadlock; báo lỗi thay vì lặng lẽ ghi hay mất
        if (dbContext.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException("Thêm, sửa entity phải nằm trong việc truyền vào RunInTransactionAsync.");
        }

        _isRunning = true;
        try
        {
            return await RunWithDeadlockRetryAsync(work, finish, cancellationToken);
        }
        finally
        {
            _isRunning = false;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        // Ngoài transaction thì EF commit ngay, phần đã lưu không huỷ được nếu bước sau hỏng
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Lưu giữa chừng phải nằm trong RunInTransactionAsync.");
        }

        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<TResult> RunWithDeadlockRetryAsync<TResult>(
        Func<CancellationToken, Task<TResult>> work,
        FinishTransaction finish,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await RunOnceAsync(work, finish, cancellationToken);
            }
            catch (Exception exception)
            {
                // Entity thêm ở lần chạy hỏng vẫn đang được theo dõi: bỏ đi để lần sau không ghi hai lần,
                // và để scope không còn entity chờ lưu sau khi báo lỗi
                dbContext.ChangeTracker.Clear();
                if (FindKnownConstraint(exception) is { } knownConstraint)
                {
                    throw knownConstraint.ToError();
                }

                if (attempt >= MaxAttempts || !IsDeadlock(exception))
                {
                    throw;
                }

                // Transaction đã bị PostgreSQL huỷ và đã đóng ở RunOnceAsync; ghi lại để biết deadlock có hay xảy ra không
                LogDeadlockRetry(logger, attempt + 1);
            }
        }
    }

    private async Task<TResult> RunOnceAsync<TResult>(
        Func<CancellationToken, Task<TResult>> work,
        FinishTransaction finish,
        CancellationToken cancellationToken)
    {
        // Đóng transaction mà chưa commit thì PostgreSQL huỷ mọi thay đổi
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var result = await work(cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await finish(transaction, cancellationToken);
        return result;
    }

    private static Task CommitAsync(IDbContextTransaction transaction, CancellationToken cancellationToken) =>
        transaction.CommitAsync(cancellationToken);

    private async Task RollBackAsync(IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        await transaction.RollbackAsync(cancellationToken);

        // Entity trong bộ nhớ mang giá trị của lần làm thử, không còn đúng với cơ sở dữ liệu
        dbContext.ChangeTracker.Clear();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Gặp deadlock, chạy lại việc ghi lần {Attempt}")]
    private static partial void LogDeadlockRetry(ILogger logger, int attempt);

    private static bool IsDeadlock(Exception exception) =>
        FindPostgresException(exception) is { SqlState: DeadlockDetected };

    private KnownConstraint? FindKnownConstraint(Exception exception)
    {
        var constraintName = FindPostgresException(exception)?.ConstraintName;
        return constraintName is null
            ? null
            : knownConstraints.FirstOrDefault(constraint => constraint.Name == constraintName);
    }

    // EF Core có thể bọc lỗi của PostgreSQL trong DbUpdateException, nên dò cả lỗi bên trong
    private static PostgresException? FindPostgresException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgresException)
            {
                return postgresException;
            }
        }

        return null;
    }
}

/// <summary>Kết quả rỗng cho việc ghi không trả gì, để dùng chung đường chạy có kết quả.</summary>
file sealed class NoResult
{
    public static readonly NoResult Value = new();
}
