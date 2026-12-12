using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rental.Domain.Cashbook;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Configurations;

internal sealed class FundConfiguration : IEntityTypeConfiguration<Fund>
{
    public void Configure(EntityTypeBuilder<Fund> builder)
    {
        builder.ToTable("funds", RentalSchema.Name);

        builder.Property(fund => fund.Name).HasMaxLength(Fund.MaxNameLength);
        builder.HasOne<Property>().WithMany().HasForeignKey(fund => fund.PropertyId);

        // Đúng một quỹ tiền mặt mỗi khu (mục 17.9): ràng buộc chặn quỹ thứ hai, use case tạo quỹ cùng lúc với khu
        builder.HasIndex(fund => fund.PropertyId, "ux_rental_funds_property_id_cash")
            .IsUnique()
            .HasFilter("kind = 'CASH'");
    }
}
