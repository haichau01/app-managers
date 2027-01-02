using AppManagers.Shared.Backup;
using CarWash.Application.Trash;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CarWash.Api.Trash;

/// <summary>Mỗi giờ xoá hẳn những gì đã ở Thùng rác đủ 30 ngày (F54). Lỗi thì ghi log và thử lại giờ sau, app vẫn chạy.</summary>
internal sealed partial class TrashCleanupWorker(
    IServiceScopeFactory scopeFactory, BackupImportGate importGate, TimeProvider timeProvider, ILogger<TrashCleanupWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                // Đang nạp bản sao lưu rửa xe thì để giờ sau
                using var write = importGate.TryEnterWrite("car-wash");
                if (write is not null)
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<TrashService>().PurgeExpiredAsync(stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogFailure(logger, exception);
            }
        }
    }

    [LoggerMessage(LogLevel.Error, "Chưa xoá hẳn được mục hết hạn trong Thùng rác rửa xe, sẽ thử lại sau một giờ.")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
