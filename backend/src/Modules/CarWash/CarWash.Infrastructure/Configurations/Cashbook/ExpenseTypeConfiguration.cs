using AppManagers.Infrastructure.Persistence;
using CarWash.Domain.Cashbook;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Cashbook;

internal sealed class ExpenseTypeConfiguration : IEntityTypeConfiguration<ExpenseType>
{
    public void Configure(EntityTypeBuilder<ExpenseType> builder)
    {
        builder.ToTable("expense_types");
        builder.Property(type => type.Name).HasMaxLength(ExpenseType.MaxNameLength);
        // Tên không trùng, không phân biệt hoa thường (M20)
        builder.HasIndex(type => type.Name, "ux_expense_types_name").IsUnique().UseCollation(DatabaseCollations.CaseInsensitive);
    }
}
