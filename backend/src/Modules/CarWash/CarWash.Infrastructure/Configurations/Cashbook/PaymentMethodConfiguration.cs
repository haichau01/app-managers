using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Trash;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Configurations.Cashbook;

internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.IsTrashable<PaymentMethod, CarWashTrashEntry>();
        // 9.3: tiền mặt luôn vào quỹ tiền mặt, nên hình thức tiền mặt phải có quỹ
        builder.ToTable(
            "payment_methods",
            table => table.HasCheckConstraint("ck_payment_methods_cash_has_fund", "kind <> 'CASH' OR default_fund_id IS NOT NULL"));

        builder.Property(method => method.Name).HasMaxLength(PaymentMethod.MaxNameLength);

        builder.HasOne<Fund>().WithMany().HasForeignKey(method => method.DefaultFundId);
        // Tên không trùng, không phân biệt hoa thường (M20)
        builder.HasIndex(method => method.Name, "ux_payment_methods_name").IsUnique().HasFilter("trash_entry_id IS NULL").UseCollation(DatabaseCollations.CaseInsensitive);
    }
}
