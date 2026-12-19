using System.Globalization;
using System.Text;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Shared.Backup;

/// <summary>Cấp cao nhất tải bản sao lưu về máy (F50, mục 4.11, M26).</summary>
public sealed class BackupDownloadService(
    IBackupWriter backupWriter,
    IFileEncryption fileEncryption,
    PasswordService passwordService,
    IUnitOfWork unitOfWork,
    IShopSettingsRepository shopSettings,
    IAuditLogQueries auditLogQueries,
    IAuditLogger auditLogger,
    BackupDownloadSlot slot,
    TimeProvider timeProvider)
{
    public const string InvalidModulesCode = "INVALID_BACKUP_MODULES";
    public const string InvalidFilePasswordCode = "INVALID_BACKUP_PASSWORD";
    public const int MinFilePasswordLength = 12;
    public const int MaxFilePasswordLength = 128;

    private const string AllModulesFileNamePrefix = "ca-hai";

    public async Task<IReadOnlyList<LastBackupDownload>> ListLastDownloadsAsync(CancellationToken cancellationToken)
    {
        var downloads = new List<LastBackupDownload>();
        foreach (var module in backupWriter.Modules)
        {
            var latest = await auditLogQueries.FindLatestAsync(module.DownloadAction, cancellationToken);
            downloads.Add(new LastBackupDownload(module.Name, latest?.CreatedAt, latest?.UserFullName));
        }

        return downloads;
    }

    /// <summary>Kiểm tra trước khi gửi byte đầu tiên, vì sau đó không báo lỗi bằng câu chữ được nữa.</summary>
    public async Task<BackupDownload> PrepareAsync(
        long userId,
        IReadOnlyList<string> moduleNames,
        string currentPassword,
        string filePassword,
        CancellationToken cancellationToken)
    {
        var modules = backupWriter.Modules.Where(module => moduleNames.Contains(module.Name, StringComparer.Ordinal)).ToList();
        if (modules.Count == 0 || modules.Count != moduleNames.Count)
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, InvalidModulesCode, "Chọn phần cần tải: rửa xe, nhà trọ hoặc cả hai.");
        }

        var normalizedFilePassword = NormalizeFilePassword(filePassword);
        await passwordService.ConfirmOwnPasswordAsync(userId, currentPassword, cancellationToken);

        var prefix = modules.Count == backupWriter.Modules.Count ? AllModulesFileNamePrefix : modules[0].FileNamePrefix;
        var today = VietnamClock.DateOf(timeProvider.GetUtcNow()).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new BackupDownload($"{prefix}-{today}.gpg", modules, normalizedFilePassword);
    }

    /// <summary>
    /// Gửi file. Lỗi giữa chừng thì ném ra để kết nối bị ngắt: trình duyệt báo tải hỏng, không lưu file thiếu.
    /// Ghi nhật ký trước khi kết thúc phản hồi, nên tải xong là chắc chắn có trong nhật ký.
    /// </summary>
    public async Task WriteAsync(BackupDownload download, Stream destination, CancellationToken cancellationToken)
    {
        using var _ = slot.Acquire();

        await fileEncryption.EncryptAsync(
            (content, contentToken) => backupWriter.WriteAsync(download.Modules, content, contentToken),
            download.FilePassword,
            destination,
            cancellationToken);

        await unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var shop = await shopSettings.FindForUpdateAsync(transactionToken) ?? throw TestDataReset.ShopNotInitialized();
                foreach (var module in download.Modules)
                {
                    auditLogger.Log(module.DownloadAction, ShopSettingsAudit.ShopSettingsTable, shop.Id, null, null);
                }
            },
            cancellationToken);
    }

    // gpg chỉ đọc mật khẩu đến hết dòng đầu, nên không nhận ký tự xuống dòng. Chuẩn hoá Unicode vì cùng chữ "ậ",
    // iPhone và máy Windows có thể gửi hai chuỗi byte khác nhau, lúc mở file sẽ báo sai mật khẩu
    private static string NormalizeFilePassword(string filePassword)
    {
        if (filePassword.Length is < MinFilePasswordLength or > MaxFilePasswordLength || filePassword.Any(char.IsControl))
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidFilePasswordCode,
                $"Mật khẩu file từ {MinFilePasswordLength} đến {MaxFilePasswordLength} ký tự.");
        }

        return filePassword.Normalize(NormalizationForm.FormC);
    }
}

/// <param name="DownloadedAt">Null khi chưa tải lần nào.</param>
public sealed record LastBackupDownload(string Module, DateTimeOffset? DownloadedAt, string? DownloadedBy);

/// <summary>Lần tải đã qua kiểm tra, chờ gửi. Không phải record để không tự in mật khẩu ra log.</summary>
public sealed class BackupDownload(string fileName, IReadOnlyList<BackupModule> modules, string filePassword)
{
    public string FileName { get; } = fileName;

    internal IReadOnlyList<BackupModule> Modules { get; } = modules;

    internal string FilePassword { get; } = filePassword;
}
