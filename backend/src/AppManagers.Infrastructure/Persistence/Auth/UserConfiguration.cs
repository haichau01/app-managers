using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppManagers.Infrastructure.Persistence.Auth;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", table =>
        {
            table.HasCheckConstraint("ck_users_failed_login_count", "failed_login_count >= 0");

            // T19: tên đăng nhập lưu chữ thường, nên chỉ mục không trùng cũng chặn "Lan" và "lan"
            table.HasCheckConstraint("ck_users_username_lower_case", "username = lower(username)");
        });

        builder.Property(user => user.Username).HasMaxLength(30);
        builder.Property(user => user.DisplayName).HasMaxLength(User.MaxDisplayNameLength);
        builder.HasIndex(user => user.Username).IsUnique();
    }
}
