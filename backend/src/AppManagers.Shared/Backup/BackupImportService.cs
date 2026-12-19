using System.Text;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Shared.Backup;

/// <summary>Kiểm tra và nạp bản sao lưu (F51, mục 4.11): hoặc xong mọi phần được chọn, hoặc không đổi gì.</summary>
public sealed class BackupImportService(
    IBackupWriter backupWriter,
    IBackupImporter backupImporter,
    IFileEncryption fileEncryption,
    IUnitOfWork unitOfWork,
    IShopSettingsRepository shopSettings,
    IAuditLogger auditLogger,
    IAuditLogQueries auditLogQueries,
    IEnumerable<ITestDataEraser> testDataErasers,
    PasswordService passwordService,
    BackupSlot slot,
    BackupImportGate gate)
{
    public const string AllModules = "all";

    /// <summary>Trường trong nhật ký giữ mã lần nạp, tên theo JSON của nhật ký.</summary>
    private const string ImportIdField = "importId";

    /// <summary>So file với dữ liệu đang có, chưa đổi gì (M26, nút Kiểm tra file).</summary>
    public async Task<BackupComparison> CompareAsync(
        long userId, string currentPassword, string filePassword, Stream file, CancellationToken cancellationToken)
    {
        // Trước khi nhận file (mục 16.5)
        await passwordService.ConfirmOwnPasswordAsync(userId, currentPassword, cancellationToken);
        using var _ = slot.Acquire();

        var password = Normalize(filePassword);
        var readOnce = new ReadOnceFile(file);
        return await unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var backup = await StageAsync(modules: null, readOnce.Read(), password, transactionToken);
                var comparisons = new List<ModuleComparison>();
                foreach (var module in backup.Modules)
                {
                    comparisons.Add(await IsBeforeTestDataResetAsync(module, backup, transactionToken)
                        ? ModuleComparison.Unusable(module.Name, BackupImportErrors.TestDataResetCode)
                        : await backupImporter.CompareAsync(module, backup, transactionToken));
                }

                return new BackupComparison(backup.ShopName, backup.CreatedAt, comparisons);
            },
            cancellationToken);
    }

    /// <summary>Đưa các phần đã chọn lên đúng như file, trong một transaction (M26, nút Nạp dữ liệu).</summary>
    public async Task ImportNewerAsync(
        long userId, ImportBackupRequest request, string currentPassword, string filePassword, Stream file, CancellationToken cancellationToken)
    {
        var modules = backupWriter.Modules.Where(module => request.Modules.Contains(module.Name, StringComparer.Ordinal)).ToList();
        if (modules.Count == 0 || modules.Count != request.Modules.Count)
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, BackupDownloadService.InvalidModulesCode, "Chọn phần cần nạp.");
        }

        await passwordService.ConfirmOwnPasswordAsync(userId, currentPassword, cancellationToken);
        using var taken = slot.Acquire();
        using var running = gate.Begin(request.ImportId);

        var password = Normalize(filePassword);
        var readOnce = new ReadOnceFile(file);
        await LoggingRejectionAsync(
            modules,
            request.ImportId,
            () => unitOfWork.RunInTransactionAsync(
                async transactionToken =>
                {
                    // Chỉ lúc nhận file mới dừng theo người gửi. Nhận đủ rồi thì mất kết nối vẫn nạp cho xong (M26)
                    var backup = await StageAsync(modules, readOnce.Read(), password, cancellationToken);
                    if (request.ShopName.Trim() != backup.ShopName)
                    {
                        throw BackupImportErrors.WrongShopName();
                    }

                    await gate.CloseAsync(modules, transactionToken);
                    var importedModules = new List<ImportedModule>();
                    foreach (var module in modules)
                    {
                        if (await IsBeforeTestDataResetAsync(module, backup, transactionToken))
                        {
                            throw BackupImportErrors.TestDataReset(module.Name);
                        }

                        importedModules.Add(await backupImporter.ImportNewerModuleAsync(module, backup, transactionToken));
                    }

                    await LogImportAsync(modules, importedModules, backup, request.ImportId, transactionToken);
                    return backup;
                },
                CancellationToken.None));
    }

    /// <summary>
    /// Máy mất kết nối giữa lúc nạp hỏi lại kết quả (M26). Đọc từ nhật ký, ghi cùng transaction với dữ liệu,
    /// nên đúng cả khi máy chủ khởi động lại giữa chừng.
    /// </summary>
    public async Task<BackupImportStatus> FindStatusAsync(Guid importId, CancellationToken cancellationToken)
    {
        if (gate.IsRunning(importId))
        {
            return BackupImportStatus.Running;
        }

        var importActions = backupWriter.Modules.Select(module => module.ImportAction).ToList();
        return await auditLogQueries.ExistsWithNewValueAsync(importActions, ImportIdField, importId.ToString(), cancellationToken)
            ? BackupImportStatus.Succeeded
            : BackupImportStatus.NotImported;
    }

    /// <summary>Lệnh import-backup: nạp vào máy chủ mới, còn trống.</summary>
    /// <param name="moduleName">"all" hoặc tên một phần.</param>
    public async Task<BackupImportResult> ImportIntoEmptyAsync(
        string? moduleName, Stream file, string filePassword, CancellationToken cancellationToken)
    {
        var modules = ModulesOf(moduleName);

        var password = Normalize(filePassword);
        var readOnce = new ReadOnceFile(file);
        return await LoggingRejectionAsync(
            modules,
            importId: null,
            () => unitOfWork.RunInTransactionAsync(
                async transactionToken =>
                {
                    var backup = await StageAsync(modules, readOnce.Read(), password, transactionToken);
                    var importedModules = new List<ImportedModule>();
                    foreach (var module in modules)
                    {
                        importedModules.Add(await backupImporter.ImportIntoEmptyModuleAsync(module, transactionToken));
                    }

                    await LogImportAsync(modules, importedModules, backup, importId: null, transactionToken);
                    return new BackupImportResult(backup, importedModules);
                },
                cancellationToken));
    }

    // BackupDownloadService cũng chuẩn hoá như vậy trước khi mã hoá
    private static string Normalize(string filePassword) => filePassword.Normalize(NormalizationForm.FormC);

    private Task<StagedBackup> StageAsync(
        IReadOnlyList<BackupModule>? modules, Stream file, string password, CancellationToken cancellationToken) =>
        fileEncryption.DecryptAsync(
            file, password, (content, contentToken) => backupImporter.StageAsync(modules, content, contentToken), cancellationToken);

    // Bảng kết quả mục 4.11: nạp lại file cũ thì dữ liệu thử sống lại
    private Task<bool> IsBeforeTestDataResetAsync(BackupModule module, StagedBackup backup, CancellationToken cancellationToken) =>
        auditLogQueries.ExistsAfterAsync(
            testDataErasers.Single(eraser => eraser.ModuleName == module.Name).ResetAction, backup.CreatedAt, cancellationToken);

    private async Task LogImportAsync(
        IReadOnlyList<BackupModule> modules,
        IReadOnlyList<ImportedModule> importedModules,
        StagedBackup backup,
        Guid? importId,
        CancellationToken cancellationToken)
    {
        var shop = await shopSettings.FindForUpdateAsync(cancellationToken) ?? throw TestDataReset.ShopNotInitialized();
        foreach (var (module, imported) in modules.Zip(importedModules))
        {
            auditLogger.Log(
                module.ImportAction,
                ShopSettingsAudit.ShopSettingsTable,
                shop.Id,
                null,
                new { ImportId = importId, FileCreatedAt = backup.CreatedAt, imported.AddedRows, imported.UpdatedRows });
        }
    }

    // Mục 11.5: lần nạp bị từ chối cũng ghi. Máy chủ còn trống thì chưa có thông tin tiệm để ghi vào; lệnh đã báo trên màn hình
    private async Task<TResult> LoggingRejectionAsync<TResult>(
        IReadOnlyList<BackupModule> modules, Guid? importId, Func<Task<TResult>> importAsync)
    {
        try
        {
            return await importAsync();
        }
        catch (BusinessRuleException exception)
        {
            await unitOfWork.RunInTransactionAsync(
                async transactionToken =>
                {
                    if (await shopSettings.FindForUpdateAsync(transactionToken) is not { } shop)
                    {
                        return;
                    }

                    foreach (var module in modules)
                    {
                        auditLogger.Log(
                            module.RejectImportAction,
                            ShopSettingsAudit.ShopSettingsTable,
                            shop.Id,
                            null,
                            new { ImportId = importId, Reason = exception.Message });
                    }
                },
                CancellationToken.None);
            throw;
        }
    }

    private IReadOnlyList<BackupModule> ModulesOf(string? moduleName)
    {
        if (moduleName == AllModules)
        {
            return backupWriter.Modules;
        }

        return backupWriter.Modules.SingleOrDefault(module => module.Name == moduleName) is { } selected
            ? [selected]
            : throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                TestDataReset.UnknownModuleCode,
                $"Ghi rõ phần cần nạp sau lệnh: {AllModules}, {string.Join(", ", backupWriter.Modules.Select(module => module.Name))}.");
    }
}

public sealed record BackupImportResult(StagedBackup Backup, IReadOnlyList<ImportedModule> Modules);

/// <param name="ImportId">Mã app sinh cho lần nạp, để hỏi lại kết quả khi mất kết nối.</param>
/// <param name="ShopName">Tên tiệm người dùng gõ lại để xác nhận.</param>
public sealed record ImportBackupRequest(Guid ImportId, IReadOnlyList<string> Modules, string ShopName);

public enum BackupImportStatus
{
    Running,
    Succeeded,
    NotImported,
}

/// <summary>
/// File gửi từ trình duyệt chỉ đọc được một lần, còn transaction gặp deadlock thì chạy lại từ đầu: lúc đó báo thử lại,
/// không đọc tiếp phần còn sót rồi báo nhầm là file hỏng. File trên máy chủ thì tua lại được.
/// </summary>
file sealed class ReadOnceFile(Stream file)
{
    private bool _isRead;

    public Stream Read()
    {
        if (file.CanSeek)
        {
            file.Position = 0;
        }
        else if (_isRead)
        {
            throw BackupImportErrors.SystemBusy();
        }

        _isRead = true;
        return file;
    }
}
