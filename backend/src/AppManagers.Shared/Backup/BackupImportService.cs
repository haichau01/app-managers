using System.Text;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Shared.Backup;

/// <summary>Nạp bản sao lưu vào máy chủ mới, còn trống (F51, mục 4.11): hoặc xong mọi phần được chọn, hoặc không đổi gì.</summary>
public sealed class BackupImportService(
    IBackupWriter backupWriter,
    IBackupImporter backupImporter,
    IFileEncryption fileEncryption,
    IUnitOfWork unitOfWork,
    IShopSettingsRepository shopSettings,
    IAuditLogger auditLogger)
{
    public const string AllModules = "all";

    /// <param name="moduleName">"all" hoặc tên một phần.</param>
    /// <param name="file">File đã mã hoá; phải tua lại được vì gặp deadlock thì đọc lại từ đầu.</param>
    public async Task<BackupImportResult> ImportIntoEmptyAsync(
        string? moduleName, Stream file, string filePassword, CancellationToken cancellationToken)
    {
        var modules = ModulesOf(moduleName);

        // BackupDownloadService cũng chuẩn hoá như vậy trước khi mã hoá
        var password = filePassword.Normalize(NormalizationForm.FormC);

        try
        {
            return await unitOfWork.RunInTransactionAsync(
                transactionToken => ImportAsync(modules, file, password, transactionToken), cancellationToken);
        }
        catch (BusinessRuleException exception)
        {
            await LogRejectionAsync(modules, exception.Message, cancellationToken);
            throw;
        }
    }

    private async Task<BackupImportResult> ImportAsync(
        IReadOnlyList<BackupModule> modules, Stream file, string password, CancellationToken cancellationToken)
    {
        file.Position = 0;
        var backup = await fileEncryption.DecryptAsync(
            file, password, (content, contentToken) => backupImporter.StageAsync(modules, content, contentToken), cancellationToken);

        var importedModules = new List<ImportedModule>();
        foreach (var module in modules)
        {
            importedModules.Add(await backupImporter.ImportIntoEmptyModuleAsync(module, cancellationToken));
        }

        var shop = await shopSettings.FindForUpdateAsync(cancellationToken) ?? throw TestDataReset.ShopNotInitialized();
        foreach (var (module, imported) in modules.Zip(importedModules))
        {
            auditLogger.Log(
                module.ImportAction,
                ShopSettingsAudit.ShopSettingsTable,
                shop.Id,
                null,
                new { FileCreatedAt = backup.CreatedAt, imported.AddedRows, imported.UpdatedRows });
        }

        return new BackupImportResult(backup, importedModules);
    }

    // Mục 11.5: lần nạp bị từ chối cũng ghi. Máy chủ còn trống thì chưa có thông tin tiệm để ghi vào; lệnh đã báo trên màn hình
    private Task LogRejectionAsync(IReadOnlyList<BackupModule> modules, string reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                if (await shopSettings.FindForUpdateAsync(transactionToken) is not { } shop)
                {
                    return;
                }

                foreach (var module in modules)
                {
                    auditLogger.Log(module.RejectImportAction, ShopSettingsAudit.ShopSettingsTable, shop.Id, null, new { Reason = reason });
                }
            },
            cancellationToken);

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
