using AppManagers.Shared.Backup;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.Infrastructure.Backup;

public static class BackupSetup
{
    public static IServiceCollection AddBackup(this IServiceCollection services) =>
        services
            .AddScoped<IBackupWriter, BackupWriter>()
            .AddScoped<IBackupImporter, BackupImporter>()
            .AddSingleton<IFileEncryption, GpgFileEncryption>();
}
