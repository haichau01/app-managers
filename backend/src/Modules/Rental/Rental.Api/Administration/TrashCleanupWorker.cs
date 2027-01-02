using AppManagers.Shared.Backup;
using AppManagers.Shared.Trash;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rental.Application.Administration;
using Rental.Application.Trash;

namespace Rental.Api.Administration;

/// <summary>Mỗi giờ xoá hẳn nhà trọ và các mục của nhà trọ đã ở Thùng rác đủ 30 ngày (PF25, PF26). Lỗi thì ghi log và thử lại giờ sau, app vẫn chạy.</summary>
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
                // Đang nạp bản sao lưu nhà trọ thì để giờ sau
                using var write = importGate.TryEnterWrite("rental");
                if (write is not null)
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var properties = scope.ServiceProvider.GetRequiredService<PropertyAdministrationService>();
                    var items = scope.ServiceProvider.GetRequiredService<RentalTrashService>();
                    await TrashCleanup.RunEachAsync<Func<CancellationToken, Task>>(
                        [properties.DeleteExpiredTrashAsync, items.PurgeExpiredAsync], clean => clean(stoppingToken));
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogFailure(logger, exception);
            }
        }
    }

    [LoggerMessage(LogLevel.Error, "Chưa xoá được nhà trọ hết hạn trong Thùng rác, sẽ thử lại sau một giờ.")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
