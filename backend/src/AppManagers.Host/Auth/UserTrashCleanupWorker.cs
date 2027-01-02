using AppManagers.Shared.Auth.Application;

namespace AppManagers.Host.Auth;

/// <summary>Mỗi giờ xoá hẳn tài khoản đã xoá đủ 30 ngày (F54). Lỗi thì ghi log và thử lại giờ sau, app vẫn chạy.</summary>
internal sealed partial class UserTrashCleanupWorker(
    IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<UserTrashCleanupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<UserTrashService>().PurgeExpiredAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogFailure(logger, exception);
            }
        }
    }

    [LoggerMessage(LogLevel.Error, "Chưa xoá hẳn được tài khoản hết hạn, sẽ thử lại sau một giờ.")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
