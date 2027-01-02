using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Trash;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Configurations.Cashbook;

internal sealed class ExpenseTypeConfiguration : IEntityTypeConfiguration<ExpenseType>
{
    public void Configure(EntityTypeBuilder<ExpenseType> builder)
    {
        builder.IsTrashable<ExpenseType, CarWashTrashEntry>();
        builder.ToTable("expense_types");
        builder.Property(type => type.Name).HasMaxLength(ExpenseType.MaxNameLength);
        // Tên không trùng, không phân biệt hoa thường (M20)
        builder.HasIndex(type => type.Name, "ux_expense_types_name").IsUnique().HasFilter("trash_entry_id IS NULL").UseCollation(DatabaseCollations.CaseInsensitive);
    }
}
