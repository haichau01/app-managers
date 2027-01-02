using AppManagers.Shared.Auth.Domain;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Inventory;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using CarWash.Infrastructure.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Cashbook;

internal sealed class FundEntryConfiguration : IEntityTypeConfiguration<FundEntry>
{
    // Mỗi loại giao dịch quỹ có chiều tiền và khoá ngoại bắt buộc riêng (mục 9.3 giao_dich_quy)
    private const string LinksMatchKind =
        "(kind = 'SALE' AND direction = 'IN' AND order_id IS NOT NULL AND payment_id IS NOT NULL"
        + " AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL)"
        // Hoàn tiền trả lúc bán trỏ tới khoản thanh toán; hoàn tiền thu nợ trỏ tới phân bổ. Đúng một trong hai
        + " OR (kind = 'REFUND' AND direction = 'OUT' AND order_id IS NOT NULL"
        + " AND (payment_id IS NULL) <> (debt_allocation_id IS NULL)"
        + " AND debt_receipt_id IS NULL AND stock_document_id IS NULL)"
        + " OR (kind = 'DEBT_COLLECTION' AND direction = 'IN' AND debt_receipt_id IS NOT NULL"
        + " AND order_id IS NULL AND payment_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL)"
        + " OR (kind = 'STOCK_PURCHASE' AND direction = 'OUT' AND stock_document_id IS NOT NULL"
        + " AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL)"
        // Thu khác có thể trỏ tới đơn: phần thu dư của đơn vướng (mục 4.10)
        + " OR (kind = 'OTHER_IN' AND direction = 'IN'"
        + " AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL)"
        + " OR (kind = 'OTHER_OUT' AND direction = 'OUT'"
        + " AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL)"
        // Chuyển quỹ có hai dòng: chiều ra ở quỹ chuyển đi, chiều vào ở quỹ nhận
        + " OR (kind = 'FUND_TRANSFER'"
        + " AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL)";

    // Phiếu tạo tay ở M14 (thu khác không gắn đơn, chi khác, chuyển quỹ) phải có mã chống trùng (mục 9.3, ma_chong_trung)
    private const string ManualEntryHasIdempotencyKey =
        "NOT (kind IN ('OTHER_OUT', 'FUND_TRANSFER') OR (kind = 'OTHER_IN' AND order_id IS NULL))"
        + " OR idempotency_key IS NOT NULL";

    private const string IsFundTransfer = "kind = 'FUND_TRANSFER'";
    private const string IsNotFundTransfer = "kind <> 'FUND_TRANSFER'";

    public void Configure(EntityTypeBuilder<FundEntry> builder)
    {
        builder.ToTable("fund_entries", table =>
        {
            table.HasCheckConstraint("ck_fund_entries_amount", "amount > 0");
            table.HasCheckConstraint("ck_fund_entries_links_match_kind", LinksMatchKind);
            table.HasCheckConstraint("ck_fund_entries_expense_type_only_for_manual_payment", "expense_type_id IS NULL OR kind = 'OTHER_OUT'");
            table.HasCheckConstraint("ck_fund_entries_manual_has_idempotency_key", ManualEntryHasIdempotencyKey);
            table.HasCheckConstraint("ck_fund_entries_cancellation", CancellationChecks.CancellationMatchesStatus);
        });

        // F54, như OrderConfiguration. SQL viết tay ở CashbookQueries phải tự lọc
        builder.HasQueryFilter(entry => entry.DeletedAt == null);
        builder.Property(entry => entry.Code).HasMaxLength(20);
        builder.Property(entry => entry.Description).HasMaxLength(200);
        builder.Property(entry => entry.IdempotencyKey).HasMaxLength(36);
        builder.Property(entry => entry.CancelReason).HasMaxLength(200);

        builder.HasOne<Fund>().WithMany().HasForeignKey(entry => entry.FundId);
        builder.HasOne<Order>().WithMany().HasForeignKey(entry => entry.OrderId);
        builder.HasOne<Payment>().WithMany().HasForeignKey(entry => entry.PaymentId);
        builder.HasOne<DebtReceipt>().WithMany().HasForeignKey(entry => entry.DebtReceiptId);
        builder.HasOne<DebtAllocation>().WithMany().HasForeignKey(entry => entry.DebtAllocationId);
        builder.HasOne<StockDocument>().WithMany().HasForeignKey(entry => entry.StockDocumentId);
        builder.HasOne<ExpenseType>().WithMany().HasForeignKey(entry => entry.ExpenseTypeId);
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.CreatedById);
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.CancelledById);

        // Mã phiếu và mã chống trùng không trùng, trừ hai đầu của một lần chuyển quỹ (mục 9.3)
        // Hai chỉ mục cùng cột phải đặt tên riêng, nếu không EF gộp làm một
        builder.HasIndex(entry => entry.Code, "ux_fund_entries_code").IsUnique().HasFilter(IsNotFundTransfer);
        builder.HasIndex(entry => new { entry.Code, entry.Direction }, "ux_fund_entries_code_direction_transfer")
            .IsUnique()
            .HasFilter(IsFundTransfer);
        builder.HasIndex(entry => entry.IdempotencyKey, "ux_fund_entries_idempotency_key").IsUnique().HasFilter(IsNotFundTransfer);
        builder.HasIndex(entry => new { entry.IdempotencyKey, entry.Direction }, "ux_fund_entries_idempotency_key_direction_transfer")
            .IsUnique()
            .HasFilter(IsFundTransfer);
        // Sổ quỹ lọc theo quỹ và khoảng thời gian, xếp theo giờ (M14, mục 11.1). Dùng thay chỉ mục khoá ngoại fund_id
        builder.HasIndex(entry => new { entry.FundId, entry.OccurredAt });
        // Mỗi khoản thanh toán tối đa một SALE và một REFUND; mỗi phiếu thu nợ một DEBT_COLLECTION;
        // mỗi phân bổ tối đa một REFUND; mỗi phiếu nhập tối đa một STOCK_PURCHASE (mục 9.3)
        builder.HasIndex(entry => new { entry.PaymentId, entry.Kind }).IsUnique();
        builder.HasIndex(entry => entry.DebtReceiptId).IsUnique();
        builder.HasIndex(entry => entry.DebtAllocationId).IsUnique();
        builder.HasIndex(entry => entry.StockDocumentId).IsUnique();
    }
}
