using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppManagers.Infrastructure.Persistence.Auth;

internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");

        builder.Property(device => device.Code).HasMaxLength(10);
        builder.Property(device => device.InstallationId).HasMaxLength(36);
        builder.Property(device => device.Name).HasMaxLength(100);
        builder.HasIndex(device => device.Code).IsUnique();
        builder.HasIndex(device => device.InstallationId).IsUnique();
    }
}
