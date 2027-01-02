using AppManagers.Infrastructure.Trash;
using CarWash.Domain.Receivables;
using CarWash.Domain.Trash;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Configurations.Receivables;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.IsHiddenInTrash<Customer, CarWashTrashEntry>();
        // Cho phép nợ thì cần ít nhất điện thoại hoặc biển số, để tìm lại được khách (mục 9.3)
        builder.ToTable("customers", table =>
            table.HasCheckConstraint(
                "ck_customers_debtor_is_identifiable",
                "NOT can_owe_debt OR phone IS NOT NULL OR license_plate IS NOT NULL"));

        builder.Property(customer => customer.Name).HasMaxLength(100);
        builder.Property(customer => customer.UnaccentedName).HasMaxLength(100);
        builder.Property(customer => customer.Phone).HasMaxLength(11);
        builder.Property(customer => customer.LicensePlate).HasMaxLength(15);
    }
}
