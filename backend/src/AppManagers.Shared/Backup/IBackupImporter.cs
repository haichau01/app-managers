namespace AppManagers.Shared.Backup;

/// <summary>Nạp nội dung đã giải mã của bản sao lưu (mục 4.11, 16.5). Mọi hàm phải gọi trong cùng một transaction.</summary>
public interface IBackupImporter
{
    /// <summary>
    /// Đọc hết file, đưa các phần cần nạp vào bảng tạm; chưa đổi dữ liệu nào.
    /// File cắt ngắn hoặc sai dạng thì ném <see cref="InvalidDataException"/>.
    /// </summary>
    Task<StagedBackup> StageAsync(IReadOnlyList<BackupModule> modules, Stream content, CancellationToken cancellationToken);

    /// <summary>Ghi một phần từ bảng tạm vào hệ thống chưa có dữ liệu của phần đó.</summary>
    Task<ImportedModule> ImportIntoEmptyModuleAsync(BackupModule backupModule, CancellationToken cancellationToken);
}

public sealed record StagedBackup(string ShopName, DateTimeOffset CreatedAt);

/// <param name="UpdatedRows">Phần nạp còn trống thì chỉ thông tin tiệm và tài khoản dùng chung mới có thể được cập nhật.</param>
public sealed record ImportedModule(string Module, long AddedRows, long UpdatedRows);
