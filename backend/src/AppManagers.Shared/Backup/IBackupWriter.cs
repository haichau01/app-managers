namespace AppManagers.Shared.Backup;

/// <summary>Đọc dữ liệu của các phần được chọn, tại cùng một thời điểm, và ghi ra dạng chưa mã hoá (mục 4.11, 16.5).</summary>
public interface IBackupWriter
{
    /// <summary>Mọi phần của app, theo thứ tự hiện trên màn M26.</summary>
    IReadOnlyList<BackupModule> Modules { get; }

    Task WriteAsync(IReadOnlyList<BackupModule> modules, Stream destination, CancellationToken cancellationToken);
}
