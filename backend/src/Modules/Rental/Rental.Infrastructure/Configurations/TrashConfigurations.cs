using AppManagers.Infrastructure.Trash;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rental.Domain.Properties;
using Rental.Domain.Trash;

namespace Rental.Infrastructure.Configurations;

internal sealed class RentalTrashEntryConfiguration : IEntityTypeConfiguration<RentalTrashEntry>
{
    public void Configure(EntityTypeBuilder<RentalTrashEntry> builder)
    {
        builder.ToTable("trash_entries", RentalSchema.Name);
        builder.ConfigureTrashEntry();
        builder.HasOne<Property>().WithMany().HasForeignKey(entry => entry.PropertyId);
    }
}

internal sealed class RentalPurgedRowConfiguration : IEntityTypeConfiguration<RentalPurgedRow>
{
    public void Configure(EntityTypeBuilder<RentalPurgedRow> builder)
    {
        builder.ToTable("purged_rows", RentalSchema.Name);
        builder.ConfigurePurgedRow();
    }
}
