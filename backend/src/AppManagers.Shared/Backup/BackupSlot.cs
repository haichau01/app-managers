using AppManagers.Shared.Common;

namespace AppManagers.Shared.Backup;

/// <summary>Mỗi lúc một lần tải, kiểm tra hoặc nạp bản sao lưu (mục 4.11), để bấm nhiều lần không làm máy chủ chậm lúc đang bán. Một bộ cho cả app.</summary>
public sealed class BackupSlot
{
    public const string AlreadyRunningCode = "BACKUP_ALREADY_RUNNING";

    private int _isTaken;

    /// <returns>Trả chỗ khi Dispose.</returns>
    public IDisposable Acquire()
    {
        if (Interlocked.Exchange(ref _isTaken, 1) == 1)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Conflict, AlreadyRunningCode, "Đang có một lần tải hoặc nạp bản sao lưu khác. Chờ xong rồi thử lại.");
        }

        return new Release(this);
    }

    private sealed class Release(BackupSlot slot) : IDisposable
    {
        public void Dispose() => Interlocked.Exchange(ref slot._isTaken, 0);
    }
}
