using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Auth;

internal sealed class DeviceRepository(AppDbContext dbContext) : IDeviceRepository
{
    public Task<Device?> FindByInstallationIdAsync(string installationId, CancellationToken cancellationToken) =>
        dbContext.Set<Device>().SingleOrDefaultAsync(device => device.InstallationId == installationId, cancellationToken);

    public void Add(Device device) => dbContext.Set<Device>().Add(device);
}
