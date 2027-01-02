using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Cashbook;
using Rental.Domain.Properties;
using Rental.Domain.Trash;

namespace Rental.Infrastructure.Configurations;

internal sealed class FundConfiguration : IEntityTypeConfiguration<Fund>
{
    public void Configure(EntityTypeBuilder<Fund> builder)
    {
        builder.IsTrashable<Fund, RentalTrashEntry>();
        builder.ToTable("funds", RentalSchema.Name, table =>
            table.HasCheckConstraint("ck_rental_funds_cash_always_active", "kind <> 'CASH' OR is_active"));

        builder.Property(fund => fund.Name).HasMaxLength(Fund.MaxNameLength);
        builder.Property(fund => fund.BankName).HasMaxLength(Fund.MaxBankNameLength);
        builder.Property(fund => fund.AccountNumber).HasMaxLength(Fund.MaxAccountNumberLength);
        builder.Ignore(fund => fund.IsBankAccount);
        builder.HasOne<Property>().WithMany().HasForeignKey(fund => fund.PropertyId);

        // Đúng một quỹ tiền mặt mỗi khu (mục 17.9): ràng buộc chặn quỹ thứ hai, use case tạo quỹ cùng lúc với khu
        builder.HasIndex(fund => fund.PropertyId, "ux_rental_funds_property_id_cash")
            .IsUnique()
            .HasFilter("kind = 'CASH'");

        // Không trùng tên trong khu, không phân biệt hoa thường. Tên đứng đầu vì collation chỉ khai cho cột đầu
        builder.HasIndex(fund => new { fund.Name, fund.PropertyId })
            .IsUnique()
            .HasFilter("trash_entry_id IS NULL")
            .UseCollation(DatabaseCollations.CaseInsensitive);
    }
}
