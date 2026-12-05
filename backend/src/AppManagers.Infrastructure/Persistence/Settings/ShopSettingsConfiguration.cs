using AppManagers.Shared.Settings.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppManagers.Infrastructure.Persistence.Settings;

internal sealed class ShopSettingsConfiguration : IEntityTypeConfiguration<ShopSettings>
{
    public void Configure(EntityTypeBuilder<ShopSettings> builder)
    {
        builder.ToTable("shop_settings");

        builder.Property(settings => settings.Name).HasMaxLength(ShopSettings.MaxNameLength);
        builder.Property(settings => settings.Address).HasMaxLength(ShopSettings.MaxAddressLength);
        builder.Property(settings => settings.Phone).HasMaxLength(ShopSettings.MaxPhoneLength);
    }
}
