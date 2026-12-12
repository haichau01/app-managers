using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rental.Domain.Access;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Configurations;

internal sealed class PropertyManagerConfiguration : IEntityTypeConfiguration<PropertyManager>
{
    public void Configure(EntityTypeBuilder<PropertyManager> builder)
    {
        builder.ToTable("property_managers", RentalSchema.Name);

        builder.HasOne<User>().WithMany().HasForeignKey(manager => manager.UserId);
        builder.HasOne<Property>().WithMany().HasForeignKey(manager => manager.PropertyId);

        // Mỗi người dùng một khu (mục 17.9)
        builder.HasIndex(manager => manager.UserId).IsUnique();
    }
}
