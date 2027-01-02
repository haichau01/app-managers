using AppManagers.Shared.Auth.Domain;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Sales;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", table =>
        {
            table.HasCheckConstraint(
                "ck_orders_amounts",
                "total_list_amount >= 0 AND total_line_amount >= 0 AND order_discount_amount >= 0"
                + " AND amount_due >= 0 AND cash_received >= 0 AND change_amount >= 0 AND debt_amount >= 0");
            table.HasCheckConstraint(
                "ck_orders_order_discount_matches_type",
                "(order_discount_type IS NOT DISTINCT FROM 'PERCENT') = (order_discount_percent IS NOT NULL)"
                + " AND (order_discount_percent IS NULL OR order_discount_percent BETWEEN 0 AND 100)");
            // Lưu tạm chưa có mã hoá đơn; hoàn tất có mã hoá đơn, mã lần thanh toán, người thu, giờ hoàn tất (mục 4.3)
            table.HasCheckConstraint(
                "ck_orders_draft_has_no_invoice",
                "status <> 'DRAFT' OR (invoice_code IS NULL AND payment_attempt_id IS NULL AND completed_at IS NULL)");
            table.HasCheckConstraint(
                "ck_orders_completed_has_invoice",
                "status <> 'COMPLETED'"
                + " OR (invoice_code IS NOT NULL AND payment_attempt_id IS NOT NULL AND collected_by_id IS NOT NULL AND completed_at IS NOT NULL)");
            // Huỷ đơn lưu tạm không cần lý do; huỷ hoá đơn thì cần (mục 9.3, ly_do_huy)
            table.HasCheckConstraint(
                "ck_orders_cancellation",
                "(status = 'CANCELLED') = (cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL)"
                + " AND (status <> 'CANCELLED' OR invoice_code IS NULL OR cancel_reason IS NOT NULL)"
                + " AND (status = 'CANCELLED' OR cancel_reason IS NULL)");
            // Chỉ hoá đơn vào Thùng rác, kèm người xoá (F54)
            table.HasCheckConstraint(
                "ck_orders_deletion",
                "(deleted_at IS NULL) = (deleted_by_id IS NULL) AND (deleted_at IS NULL OR invoice_code IS NOT NULL)");
            table.HasCheckConstraint("ck_orders_debt_has_customer", "debt_amount = 0 OR customer_id IS NOT NULL");
            // Đơn ngoại tuyến có máy bán, lần kết nối cuối, mã tạm, giờ đồng bộ (mục 4.10)
            table.HasCheckConstraint(
                "ck_orders_offline_details",
                "is_offline = (device_id IS NOT NULL AND last_connected_at IS NOT NULL AND temporary_code IS NOT NULL AND synced_at IS NOT NULL)");
            // Khách đưa trừ thối là tiền mặt vào quỹ, không âm (mục 6.1, quy tắc 14); ghi nợ = phải trả − tổng khoản thanh toán (mục 9.3)
            table.HasCheckConstraint("ck_orders_change_within_cash", "change_amount <= cash_received");
            table.HasCheckConstraint("ck_orders_debt_within_amount_due", "debt_amount <= amount_due");
            // Kiểu giảm cả đơn để trống nghĩa là không giảm
            table.HasCheckConstraint(
                "ck_orders_no_discount_type_no_discount",
                "order_discount_type IS NOT NULL OR order_discount_amount = 0");
            // Phải trả = tổng thành tiền − giảm cả đơn (mục 6.1, quy tắc 4); thu thiếu ở 4.10.8 đã cộng vào giảm cả đơn
            table.HasCheckConstraint(
                "ck_orders_amount_due_matches_lines",
                "invoice_code IS NULL OR amount_due = total_line_amount - order_discount_amount");
            // Đơn lưu tạm chưa thu tiền, chưa ghi nợ
            table.HasCheckConstraint(
                "ck_orders_draft_has_no_money",
                "status <> 'DRAFT' OR (cash_received = 0 AND change_amount = 0 AND debt_amount = 0)");
            table.HasCheckConstraint("ck_orders_version", "version >= 0");
        });

        // F54: hoá đơn trong Thùng rác không tính ở đâu. Chỗ cần thấy (chống gửi lại, khôi phục) dùng IgnoreQueryFilters
        builder.HasQueryFilter(order => order.DeletedAt == null);
        builder.Ignore(order => order.OrderDiscount);
        builder.Property(order => order.OrderCode).HasMaxLength(20);
        builder.Property(order => order.InvoiceCode).HasMaxLength(20);
        builder.Property(order => order.LicensePlate).HasMaxLength(15);
        builder.Property(order => order.CustomerName).HasMaxLength(100);
        builder.Property(order => order.CustomerPhone).HasMaxLength(11);
        builder.Property(order => order.CustomerUnaccentedName).HasMaxLength(100);
        builder.Property(order => order.OrderDiscountPercent).HasPrecision(5, 2);
        builder.Property(order => order.CancelReason).HasMaxLength(200);
        builder.Property(order => order.ClientOrderId).HasMaxLength(36);
        builder.Property(order => order.PaymentAttemptId).HasMaxLength(36);
        builder.Property(order => order.TemporaryCode).HasMaxLength(20);

        // Dòng hàng thuộc đơn: nạp cùng đơn, lưu cùng đơn
        builder.HasMany(order => order.Lines).WithOne().HasForeignKey(line => line.OrderId);
        builder.Navigation(order => order.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(order => order.Payments).WithOne().HasForeignKey(payment => payment.OrderId);
        builder.Navigation(order => order.Payments).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<User>().WithMany().HasForeignKey(order => order.CreatedById);
        builder.HasOne<User>().WithMany().HasForeignKey(order => order.CollectedById);
        builder.HasOne<User>().WithMany().HasForeignKey(order => order.CancelledById);
        builder.HasOne<User>().WithMany().HasForeignKey(order => order.DeletedById);
        builder.HasOne<Customer>().WithMany().HasForeignKey(order => order.CustomerId);
        builder.HasOne<Device>().WithMany().HasForeignKey(order => order.DeviceId);
        builder.HasOne<Order>().WithMany().HasForeignKey(order => order.RecreatedFromOrderId);

        builder.HasIndex(order => order.OrderCode).IsUnique();
        builder.HasIndex(order => order.InvoiceCode).IsUnique();
        builder.HasIndex(order => order.ClientOrderId).IsUnique();
        builder.HasIndex(order => order.PaymentAttemptId).IsUnique();
        builder.HasIndex(order => order.RecreatedFromOrderId).IsUnique();
        // Danh sách hoá đơn, báo cáo lọc theo giờ hoàn tất; tab Đã huỷ lọc theo giờ huỷ (M08, mục 11.1)
        builder.HasIndex(order => order.CompletedAt);
        builder.HasIndex(order => order.CancelledAt).HasFilter("cancelled_at IS NOT NULL");
        // Tab Đang chờ: đơn lưu tạm, chờ lâu nhất trước (M08); chỉ mục nhỏ vì đơn lưu tạm ít
        builder.HasIndex(order => new { order.CreatedAt, order.Id }, "ix_orders_drafts_created_at").HasFilter("status = 'DRAFT'");
    }
}
