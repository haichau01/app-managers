using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Receivables;

internal sealed class DebtAllocationConfiguration : IEntityTypeConfiguration<DebtAllocation>
{
    public void Configure(EntityTypeBuilder<DebtAllocation> builder)
    {
        builder.ToTable("debt_allocations", table => table.HasCheckConstraint("ck_debt_allocations_amount", "amount > 0"));

        builder.HasOne<DebtReceipt>().WithMany().HasForeignKey(allocation => allocation.DebtReceiptId);
        builder.HasOne<Order>().WithMany().HasForeignKey(allocation => allocation.OrderId);

        builder.HasIndex(allocation => new { allocation.DebtReceiptId, allocation.OrderId }).IsUnique();
    }
}
