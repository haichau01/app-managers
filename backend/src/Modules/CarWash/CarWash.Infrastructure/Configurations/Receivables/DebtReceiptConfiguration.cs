using AppManagers.Infrastructure.Trash;
using AppManagers.Shared.Auth.Domain;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Receivables;
using CarWash.Domain.Trash;
using CarWash.Infrastructure.Configurations.Common;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Configurations.Receivables;

internal sealed class DebtReceiptConfiguration : IEntityTypeConfiguration<DebtReceipt>
{
    public void Configure(EntityTypeBuilder<DebtReceipt> builder)
    {
        builder.IsHiddenInTrash<DebtReceipt, CarWashTrashEntry>();
        // "Số tiền bằng tổng các phân bổ" cần đọc bảng khác: kiểm tra ở use case thu nợ
        builder.ToTable("debt_receipts", table =>
        {
            table.HasCheckConstraint("ck_debt_receipts_amounts", "amount > 0 AND cash_received >= 0 AND change_amount >= 0");
            // Khách đưa dư thì thối lại, chỉ ghi số thực giữ (mục 6.5, quy tắc 3)
            table.HasCheckConstraint(
                "ck_debt_receipts_change",
                "change_amount <= cash_received AND (cash_received = 0 OR amount = cash_received - change_amount)");
            table.HasCheckConstraint("ck_debt_receipts_cancellation", CancellationChecks.CancellationMatchesStatus);
        });

        builder.Property(receipt => receipt.Code).HasMaxLength(20);
        builder.Property(receipt => receipt.CancelReason).HasMaxLength(200);
        builder.Property(receipt => receipt.IdempotencyKey).HasMaxLength(36);

        builder.HasOne<Customer>().WithMany().HasForeignKey(receipt => receipt.CustomerId);
        builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(receipt => receipt.PaymentMethodId);
        builder.HasOne<Fund>().WithMany().HasForeignKey(receipt => receipt.FundId);
        builder.HasOne<User>().WithMany().HasForeignKey(receipt => receipt.CreatedById);
        builder.HasOne<User>().WithMany().HasForeignKey(receipt => receipt.CancelledById);
        builder.HasMany(receipt => receipt.Allocations).WithOne().HasForeignKey(allocation => allocation.DebtReceiptId);
        builder.Navigation(receipt => receipt.Allocations).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(receipt => receipt.Code).IsUnique();
        builder.HasIndex(receipt => receipt.IdempotencyKey).IsUnique();
    }
}
