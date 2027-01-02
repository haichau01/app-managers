using AppManagers.Infrastructure.Trash;
using CarWash.Domain.Trash;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations;

internal sealed class TrashEntryConfiguration : IEntityTypeConfiguration<CarWashTrashEntry>
{
    public void Configure(EntityTypeBuilder<CarWashTrashEntry> builder)
    {
        builder.ToTable("trash_entries");
        builder.ConfigureTrashEntry();
    }
}

internal sealed class PurgedRowConfiguration : IEntityTypeConfiguration<CarWashPurgedRow>
{
    public void Configure(EntityTypeBuilder<CarWashPurgedRow> builder)
    {
        builder.ToTable("purged_rows");
        builder.ConfigurePurgedRow();
    }
}
