using AppManagers.Infrastructure.Trash;
using AppManagers.Shared.Auth.Domain;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Inventory;
using CarWash.Domain.Trash;
using CarWash.Infrastructure.Configurations.Common;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Configurations.Inventory;

internal sealed class StockDocumentConfiguration : IEntityTypeConfiguration<StockDocument>
{
    public void Configure(EntityTypeBuilder<StockDocument> builder)
    {
        builder.IsHiddenInTrash<StockDocument, CarWashTrashEntry>();
        builder.ToTable("stock_documents", table =>
        {
            table.HasCheckConstraint("ck_stock_documents_total_amount", "total_amount >= 0");
            // Chỉ phiếu nhập trả tiền hàng từ quỹ (mục 9.3, quy_id)
            table.HasCheckConstraint("ck_stock_documents_fund_only_for_purchase", "fund_id IS NULL OR kind = 'PURCHASE'");
            // Kiểm kho không có đơn giá, thành tiền (mục 9.3, dong_phieu_kho)
            table.HasCheckConstraint("ck_stock_documents_stocktake_has_no_amount", "kind <> 'STOCKTAKE' OR total_amount = 0");
            table.HasCheckConstraint("ck_stock_documents_cancellation", CancellationChecks.CancellationMatchesStatus);
        });

        builder.Property(document => document.Code).HasMaxLength(20);
        builder.Property(document => document.SupplierName).HasMaxLength(100);
        builder.Property(document => document.Note).HasMaxLength(200);
        builder.Property(document => document.CancelReason).HasMaxLength(200);
        builder.Property(document => document.IdempotencyKey).HasMaxLength(36);

        builder.HasOne<Fund>().WithMany().HasForeignKey(document => document.FundId);
        builder.HasOne<User>().WithMany().HasForeignKey(document => document.CreatedById);
        builder.HasOne<User>().WithMany().HasForeignKey(document => document.CancelledById);
        builder.HasMany(document => document.Lines).WithOne().HasForeignKey(line => line.StockDocumentId);
        builder.Navigation(document => document.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(document => document.Code).IsUnique();
        builder.HasIndex(document => document.IdempotencyKey).IsUnique();
    }
}
