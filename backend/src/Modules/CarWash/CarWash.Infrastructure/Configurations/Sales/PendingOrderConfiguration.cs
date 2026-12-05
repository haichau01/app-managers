using AppManagers.Shared.Auth.Domain;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Sales;

internal sealed class PendingOrderConfiguration : IEntityTypeConfiguration<PendingOrder>
{
    public void Configure(EntityTypeBuilder<PendingOrder> builder)
    {
        builder.ToTable("pending_orders", table =>
        {
            // Đã ghi thì có hoá đơn được tạo; đã xử lý thì biết ai xử lý, lúc nào (mục 9.3)
            table.HasCheckConstraint("ck_pending_orders_recorded_has_order", "(status = 'RECORDED') = (order_id IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_pending_orders_resolution",
                "(status = 'WAITING') = (resolved_by_id IS NULL AND resolved_at IS NULL)");
            // Bỏ đơn vướng bắt buộc có lý do (mục 4.10, quy tắc 6)
            table.HasCheckConstraint("ck_pending_orders_discarded_has_note", "status <> 'DISCARDED' OR note IS NOT NULL");
            table.HasCheckConstraint("ck_pending_orders_amounts", "amount_kept >= 0 AND server_amount_due >= 0");
        });

        builder.Property(pending => pending.PaymentAttemptId).HasMaxLength(36);
        builder.Property(pending => pending.ClientOrderId).HasMaxLength(36);
        builder.Property(pending => pending.TemporaryCode).HasMaxLength(20);
        // json, không phải jsonb: jsonb sắp lại khoá và bỏ khoá trùng, không còn nguyên văn đơn điện thoại gửi (9.3)
        builder.Property(pending => pending.Payload).HasColumnType("json");
        builder.Property(pending => pending.BlockReason).HasMaxLength(200);
        builder.Property(pending => pending.Note).HasMaxLength(200);

        builder.HasOne<User>().WithMany().HasForeignKey(pending => pending.SellerId);
        builder.HasOne<User>().WithMany().HasForeignKey(pending => pending.SenderId);
        builder.HasOne<User>().WithMany().HasForeignKey(pending => pending.ResolvedById);
        builder.HasOne<Device>().WithMany().HasForeignKey(pending => pending.DeviceId);
        builder.HasOne<Order>().WithMany().HasForeignKey(pending => pending.OrderId);

        // Gửi lại không tạo dòng mới (mục 9.3)
        builder.HasIndex(pending => pending.PaymentAttemptId).IsUnique();
        // Thanh toán đọc đơn chờ theo mã chống trùng của đơn (mục 4.3, bước 1)
        builder.HasIndex(pending => pending.ClientOrderId);
    }
}
