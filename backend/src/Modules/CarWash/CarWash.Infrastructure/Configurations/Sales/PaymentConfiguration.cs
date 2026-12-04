using CarWash.Domain.Cashbook;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Sales;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments", table => table.HasCheckConstraint("ck_payments_amount", "amount > 0"));

        builder.Property(payment => payment.PaymentMethodName).HasMaxLength(50);

        builder.HasOne<Order>().WithMany().HasForeignKey(payment => payment.OrderId);
        builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(payment => payment.PaymentMethodId);
        builder.HasOne<Fund>().WithMany().HasForeignKey(payment => payment.FundId);
    }
}
