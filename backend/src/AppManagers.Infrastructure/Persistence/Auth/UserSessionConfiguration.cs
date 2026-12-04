using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppManagers.Infrastructure.Persistence.Auth;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");

        builder.Property(session => session.TokenHash).HasMaxLength(64);
        builder.HasIndex(session => session.TokenHash).IsUnique();

        builder.HasOne<User>().WithMany().HasForeignKey(session => session.UserId);
        builder.HasOne<Device>().WithMany().HasForeignKey(session => session.DeviceId);

        // Mỗi thiết bị một phiên đang mở (mục 9.3); phiên đã kết thúc giữ lại
        builder.HasIndex(session => session.DeviceId)
            .IsUnique()
            .HasFilter("ended_at IS NULL")
            .HasDatabaseName("ux_user_sessions_device_id_open");
    }
}
