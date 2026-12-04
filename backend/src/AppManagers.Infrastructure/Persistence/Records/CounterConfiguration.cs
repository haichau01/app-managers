using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppManagers.Infrastructure.Persistence.Records;

internal sealed class CounterConfiguration : IEntityTypeConfiguration<Counter>
{
    public void Configure(EntityTypeBuilder<Counter> builder)
    {
        builder.ToTable("counters", table =>
            table.HasCheckConstraint("ck_counters_last_value", "last_value >= 0"));

        builder.Property(counter => counter.Prefix).HasMaxLength(10);
        builder.HasIndex(counter => counter.Prefix).IsUnique();
    }
}
