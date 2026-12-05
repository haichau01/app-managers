using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

public interface IDeviceRepository
{
    Task<Device?> FindByInstallationIdAsync(string installationId, CancellationToken cancellationToken);

    void Add(Device device);
}
