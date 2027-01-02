using AppManagers.Infrastructure.Trash;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Common;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;
using Rental.Domain.Trash;

namespace Rental.Infrastructure.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.IsHiddenInTrash<Tenant, RentalTrashEntry>();
        builder.ToTable("tenants", RentalSchema.Name);

        builder.Property(tenant => tenant.FullName).HasMaxLength(Tenant.MaxNameLength);
        builder.Property(tenant => tenant.Phone).HasMaxLength(Tenant.MaxPhoneLength);
        builder.Property(tenant => tenant.IdNumber).HasMaxLength(Tenant.MaxIdNumberLength);
        builder.Property(tenant => tenant.IdempotencyKey).HasMaxLength(LeaseConfiguration.IdempotencyKeyLength);
        builder.HasOne<Property>().WithMany().HasForeignKey(tenant => tenant.PropertyId);
        builder.HasIndex(tenant => tenant.IdempotencyKey).IsUnique();
    }
}

internal sealed class TenantDocumentConfiguration : IEntityTypeConfiguration<TenantDocument>
{
    private const int MaxContentTypeLength = 20;

    public void Configure(EntityTypeBuilder<TenantDocument> builder)
    {
        builder.ToTable("tenant_documents", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint(
                "ck_rental_tenant_documents_content_size", $"octet_length(content) BETWEEN 1 AND {TenantDocument.MaxContentBytes}");
            table.HasCheckConstraint(
                "ck_rental_tenant_documents_content_type", "content_type IN ('image/jpeg', 'image/png', 'image/webp')");
        });

        builder.Property(document => document.ContentType).HasMaxLength(MaxContentTypeLength);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(document => document.TenantId);
        builder.HasIndex(document => new { document.TenantId, document.Side }).IsUnique();
    }
}

internal sealed class LeaseConfiguration : IEntityTypeConfiguration<Lease>
{
    public const string OneActiveLeasePerRoom = "ux_rental_leases_room_id_active";

    public const int IdempotencyKeyLength = 36;

    public void Configure(EntityTypeBuilder<Lease> builder)
    {
        builder.IsHiddenInTrash<Lease, RentalTrashEntry>();
        builder.ToTable("leases", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint(
                "ck_rental_leases_amounts",
                $"rent BETWEEN 0 AND {PriceRules.MaxPrice} AND deposit_amount BETWEEN 0 AND {PriceRules.MaxPrice}");
            table.HasCheckConstraint("ck_rental_leases_dates", "end_date IS NULL OR end_date >= start_date");
            table.HasCheckConstraint(
                "ck_rental_leases_move_out",
                "(status = 'ENDED') = (move_out_date IS NOT NULL) AND (move_out_date IS NULL OR move_out_date >= start_date)");
            table.HasCheckConstraint(
                "ck_rental_leases_counts",
                $"occupant_count BETWEEN 1 AND {LeaseTerms.MaxCount} AND vehicle_count BETWEEN 0 AND {LeaseTerms.MaxCount}");
        });

        builder.Property(lease => lease.IdempotencyKey).HasMaxLength(IdempotencyKeyLength);
        builder.Property(lease => lease.MoveOutKey).HasMaxLength(IdempotencyKeyLength);
        builder.HasOne<Room>().WithMany().HasForeignKey(lease => lease.RoomId);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(lease => lease.MainTenantId);
        builder.HasIndex(lease => lease.IdempotencyKey).IsUnique();

        // Một phòng không có hai hợp đồng còn hiệu lực (PF02). Đặt tên riêng để không gộp với chỉ mục khoá ngoại room_id
        builder.HasIndex(lease => lease.RoomId);
        builder.HasIndex(lease => lease.RoomId, OneActiveLeasePerRoom).IsUnique().HasFilter("status = 'ACTIVE' AND trash_entry_id IS NULL");
    }
}

internal sealed class LeaseOccupantConfiguration : IEntityTypeConfiguration<LeaseOccupant>
{
    public void Configure(EntityTypeBuilder<LeaseOccupant> builder)
    {
        builder.ToTable("lease_occupants", RentalSchema.Name);

        builder.HasOne<Lease>().WithMany().HasForeignKey(occupant => occupant.LeaseId);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(occupant => occupant.TenantId);
        builder.HasIndex(occupant => new { occupant.LeaseId, occupant.TenantId }).IsUnique();
    }
}

internal sealed class LeaseServiceFeeConfiguration : IEntityTypeConfiguration<LeaseServiceFee>
{
    public void Configure(EntityTypeBuilder<LeaseServiceFee> builder)
    {
        builder.ToTable("lease_service_fees", RentalSchema.Name);

        builder.HasOne<Lease>().WithMany().HasForeignKey(row => row.LeaseId);
        builder.HasOne<ServiceFee>().WithMany().HasForeignKey(row => row.ServiceFeeId);
        builder.HasIndex(row => new { row.LeaseId, row.ServiceFeeId }).IsUnique();
    }
}

internal sealed class MeterReadingConfiguration : IEntityTypeConfiguration<MeterReading>
{
    public void Configure(EntityTypeBuilder<MeterReading> builder)
    {
        builder.ToTable("meter_readings", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint(
                "ck_rental_meter_readings_not_negative", "electricity_reading >= 0 AND (water_reading IS NULL OR water_reading >= 0)");
            table.HasCheckConstraint(
                "ck_rental_meter_readings_period",
                "(kind = 'PERIODIC' AND period IS NOT NULL AND extract(day FROM period) = 1) OR (kind IN ('MOVE_IN', 'MOVE_OUT') AND period IS NULL)");
        });

        // Đến 9.999.999,9
        builder.Property(reading => reading.ElectricityReading).HasPrecision(8, 1);
        builder.Property(reading => reading.WaterReading).HasPrecision(8, 1);
        builder.Property(reading => reading.ElectricityOldMeterFinal).HasPrecision(8, 1);
        builder.Property(reading => reading.ElectricityNewMeterStart).HasPrecision(8, 1);
        builder.Property(reading => reading.WaterOldMeterFinal).HasPrecision(8, 1);
        builder.Property(reading => reading.WaterNewMeterStart).HasPrecision(8, 1);
        builder.HasOne<Room>().WithMany().HasForeignKey(reading => reading.RoomId);
        builder.HasOne<Lease>().WithMany().HasForeignKey(reading => reading.LeaseId);

        // Đúng một lần chốt lúc nhận phòng mỗi hợp đồng
        builder.HasIndex(reading => reading.LeaseId);
        builder.HasIndex(reading => reading.LeaseId, "ux_rental_meter_readings_lease_id_move_in").IsUnique().HasFilter("kind = 'MOVE_IN'");

        // Một lần chốt mỗi hợp đồng mỗi kỳ; dòng lúc nhận phòng, trả phòng có period trống nên không vướng
        builder.HasIndex(reading => new { reading.LeaseId, reading.Period }).IsUnique();
    }
}
