namespace AppManagers.Shared.Backup;

/// <summary>
/// Cửa ghi của app trong lúc nạp bản sao lưu (mục 4.11 bước 4): đóng thì yêu cầu ghi mới bị báo thử lại, yêu cầu đang ghi dở
/// được chờ xong rồi mới nạp. Nhờ vậy việc nạp và việc bán không khoá chéo nhau. Một bộ cho cả app, vì chỉ có một ứng dụng.
/// </summary>
public sealed class BackupImportGate
{
    /// <summary>Vùng ghi dùng chung (đăng nhập, người dùng, cài đặt): đóng ở mọi lần nạp vì tài khoản thuộc cả hai phần.</summary>
    public const string SharedArea = "shared";

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    // Gửi ảnh CCCD bằng mạng chậm có thể lâu; quá mức này thì thôi nạp, không bắt mọi máy chờ
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(30);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, int> _runningWrites = new(StringComparer.Ordinal);
    private HashSet<string> _closedAreas = [];
    private Guid? _runningImportId;

    public bool IsRunning(Guid importId)
    {
        lock (_lock)
        {
            return _runningImportId == importId;
        }
    }

    /// <summary>Ghi nhớ lần nạp đang chạy, để máy mất kết nối hỏi lại được. Dispose khi nạp xong hoặc hỏng: mở lại cửa.</summary>
    public IDisposable Begin(Guid importId)
    {
        lock (_lock)
        {
            _runningImportId = importId;
        }

        return new OnDispose(() =>
        {
            lock (_lock)
            {
                _runningImportId = null;
                _closedAreas = [];
            }
        });
    }

    /// <param name="area">Tên phần ("car-wash", "rental") hoặc <see cref="SharedArea"/>.</param>
    /// <returns>Null khi vùng này đang đóng. Dispose khi ghi xong.</returns>
    public IDisposable? TryEnterWrite(string area)
    {
        lock (_lock)
        {
            if (_closedAreas.Contains(area))
            {
                return null;
            }

            _runningWrites[area] = _runningWrites.GetValueOrDefault(area) + 1;
        }

        return new OnDispose(() =>
        {
            lock (_lock)
            {
                _runningWrites[area]--;
            }
        });
    }

    /// <summary>Đóng cửa các phần sắp nạp rồi chờ việc ghi dở xong. Cửa mở lại khi Dispose lần nạp.</summary>
    public async Task CloseAsync(IEnumerable<BackupModule> modules, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _closedAreas = [SharedArea, .. modules.Select(module => module.Name)];
        }

        for (var waited = TimeSpan.Zero; HasRunningWrites(); waited += PollInterval)
        {
            if (waited >= MaxWait)
            {
                throw BackupImportErrors.SystemBusy();
            }

            await Task.Delay(PollInterval, cancellationToken);
        }
    }

    private bool HasRunningWrites()
    {
        lock (_lock)
        {
            return _closedAreas.Any(area => _runningWrites.GetValueOrDefault(area) > 0);
        }
    }

    private sealed class OnDispose(Action action) : IDisposable
    {
        public void Dispose() => action();
    }
}
