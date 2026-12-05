using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppManagers.Infrastructure.Persistence.Records;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs", table =>
            // Có người dùng khi và chỉ khi nguồn là người dùng (T3, tài liệu 1.10)
            table.HasCheckConstraint(
                "ck_audit_logs_user_matches_actor_type",
                "(actor_type = 'USER') = (user_id IS NOT NULL)"));
        builder.IsAppendOnly();

        builder.Property(log => log.Action).HasMaxLength(50);
        builder.Property(log => log.EntityType).HasMaxLength(50);
        builder.Property(log => log.OldValues).HasColumnType("jsonb");
        builder.Property(log => log.NewValues).HasColumnType("jsonb");

        builder.HasOne<User>().WithMany().HasForeignKey(log => log.UserId);
        // Màn nhật ký (M20) và chi tiết đơn (M09) tìm theo bản ghi bị tác động
        builder.HasIndex(log => new { log.EntityType, log.EntityId });
        // Màn nhật ký lọc theo ngày: không có chỉ mục thì xem một ngày cũ phải đọc lùi qua mọi dòng mới hơn
        builder.HasIndex(log => log.CreatedAt);
    }
}
