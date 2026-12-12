using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rental.Domain.Properties;
using Rental.Domain.Records;

namespace Rental.Infrastructure.Configurations;

internal sealed class RentalAuditLogConfiguration : IEntityTypeConfiguration<RentalAuditLog>
{
    public void Configure(EntityTypeBuilder<RentalAuditLog> builder)
    {
        builder.ToTable("audit_logs", RentalSchema.Name);
        builder.IsAppendOnly();

        builder.Property(log => log.Action).HasMaxLength(50);
        builder.Property(log => log.EntityType).HasMaxLength(50);
        builder.Property(log => log.OldValues).HasColumnType("jsonb");
        builder.Property(log => log.NewValues).HasColumnType("jsonb");

        builder.HasOne<User>().WithMany().HasForeignKey(log => log.UserId);
        builder.HasOne<Property>().WithMany().HasForeignKey(log => log.PropertyId);

        // Nhật ký một khu, mới nhất trước (PM15)
        builder.HasIndex(log => new { log.PropertyId, log.Id });
    }
}
