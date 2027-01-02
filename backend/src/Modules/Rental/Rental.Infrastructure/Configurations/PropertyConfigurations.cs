using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Common;
using Rental.Domain.Properties;
using Rental.Domain.Trash;

namespace Rental.Infrastructure.Configurations;

internal sealed class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.ToTable("properties", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_rental_properties_code", "code ~ '^[A-Z]{2,4}$'");
            table.HasCheckConstraint(
                "ck_rental_properties_prices",
                $"electricity_price BETWEEN 0 AND {PriceRules.MaxPrice} AND water_price BETWEEN 0 AND {PriceRules.MaxPrice}");
            table.HasCheckConstraint(
                "ck_rental_properties_billing_day",
                $"billing_day IS NULL OR billing_day BETWEEN 1 AND {PropertySettings.MaxBillingDay}");
            table.HasCheckConstraint("ck_rental_properties_deletion", "(deleted_at IS NULL) = (deleted_by_id IS NULL)");
        });

        builder.Property(property => property.Code).HasMaxLength(PropertyCode.MaxLength);
        builder.Property(property => property.Name).HasMaxLength(PropertySettings.MaxNameLength);
        builder.Property(property => property.Address).HasMaxLength(PropertySettings.MaxAddressLength);
        builder.Ignore(property => property.IsUnderMaintenance);
        builder.HasOne<User>().WithMany().HasForeignKey(property => property.DeletedById);

        // Mã đứng đầu mã phiếu nên hai khu cùng mã sẽ chung một dãy số (mục 17.9), tính cả khu trong Thùng rác
        builder.HasIndex(property => property.Code).IsUnique();
    }
}

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.IsHiddenInTrash<Room, RentalTrashEntry>();
        builder.ToTable("rooms", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_rental_rooms_rent", $"rent BETWEEN 0 AND {PriceRules.MaxPrice}");
            table.HasCheckConstraint("ck_rental_rooms_max_occupants", $"max_occupants BETWEEN 1 AND {RoomDetails.MaxOccupantLimit}");
        });

        builder.Property(room => room.Code).HasMaxLength(RoomDetails.MaxCodeLength);
        builder.Property(room => room.FloorOrWing).HasMaxLength(RoomDetails.MaxFloorOrWingLength);
        builder.HasOne<Property>().WithMany().HasForeignKey(room => room.PropertyId);

        // Không trùng trong khu (phòng đã xoá không tính), "a1" và "A1" là một. Mã đứng đầu vì collation chỉ khai cho cột đầu
        builder.HasIndex(room => new { room.Code, room.PropertyId })
            .IsUnique()
            .UseCollation(DatabaseCollations.CaseInsensitive)
            .HasFilter("trash_entry_id IS NULL");
    }
}

internal sealed class ServiceFeeConfiguration : IEntityTypeConfiguration<ServiceFee>
{
    public void Configure(EntityTypeBuilder<ServiceFee> builder)
    {
        builder.IsHiddenInTrash<ServiceFee, RentalTrashEntry>();
        builder.ToTable("service_fees", RentalSchema.Name, table =>
            table.HasCheckConstraint("ck_rental_service_fees_unit_price", $"unit_price BETWEEN 0 AND {PriceRules.MaxPrice}"));

        builder.Property(fee => fee.Name).HasMaxLength(ServiceFee.MaxNameLength);
        builder.HasOne<Property>().WithMany().HasForeignKey(fee => fee.PropertyId);
    }
}
