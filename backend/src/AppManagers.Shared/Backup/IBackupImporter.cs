namespace AppManagers.Shared.Backup;

/// <summary>Nạp nội dung đã giải mã của bản sao lưu (mục 4.11, 16.5). Mọi hàm phải gọi trong cùng một transaction.</summary>
public interface IBackupImporter
{
    /// <summary>
    /// Đọc hết file, đưa các phần cần nạp vào bảng tạm; chưa đổi dữ liệu nào.
    /// File cắt ngắn hoặc sai dạng thì ném <see cref="InvalidDataException"/>.
    /// </summary>
    /// <param name="modules">Null là mọi phần có trong file.</param>
    Task<StagedBackup> StageAsync(IReadOnlyList<BackupModule>? modules, Stream content, CancellationToken cancellationToken);

    /// <summary>Ghi một phần từ bảng tạm vào hệ thống chưa có dữ liệu của phần đó.</summary>
    Task<ImportedModule> ImportIntoEmptyModuleAsync(BackupModule backupModule, CancellationToken cancellationToken);

    /// <summary>So một phần trong bảng tạm với dữ liệu đang có, theo quy tắc ở mục 4.11. Không đổi dữ liệu.</summary>
    Task<ModuleComparison> CompareAsync(BackupModule backupModule, StagedBackup backup, CancellationToken cancellationToken);

    /// <summary>Khoá phần này, so lại, rồi đưa hệ thống lên đúng như file. Không còn là "File mới hơn" thì từ chối.</summary>
    Task<ImportedModule> ImportNewerModuleAsync(BackupModule backupModule, StagedBackup backup, CancellationToken cancellationToken);
}

/// <param name="Modules">Các phần đã đưa vào bảng tạm.</param>
public sealed record StagedBackup(string ShopName, DateTimeOffset CreatedAt, IReadOnlyList<BackupModule> Modules);

public sealed record ImportedModule(string Module, long AddedRows, long UpdatedRows);
