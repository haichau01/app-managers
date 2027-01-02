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

            // Mục 9.3 (1.15): tên bắt buộc thì không chỉ có khoảng trắng; họ trống phải lưu NULL, không lưu chuỗi rỗng
            table.HasCheckConstraint("ck_users_first_name_not_blank", "btrim(first_name) <> ''");
            table.HasCheckConstraint("ck_users_last_name_not_blank", "last_name IS NULL OR btrim(last_name) <> ''");
            table.HasCheckConstraint("ck_users_deletion", "(deleted_at IS NULL) = (deleted_by_id IS NULL)");
        });

        builder.Property(user => user.Username).HasMaxLength(30);
        builder.Property(user => user.LastName).HasMaxLength(User.MaxLastNameLength);
        builder.Property(user => user.FirstName).HasMaxLength(User.MaxFirstNameLength);
        builder.Ignore(user => user.FullName);
        // Tài khoản đã xoá không giữ chỗ tên đăng nhập (F54)
        builder.HasIndex(user => user.Username).IsUnique().HasFilter("deleted_at IS NULL");
        builder.HasOne<User>().WithMany().HasForeignKey(user => user.DeletedById);

        // Mục 2.1 (1.33): đúng một tài khoản cấp cao nhất; lệnh tạo kiểm tra trước, ràng buộc chặn khi chạy cùng lúc
        builder.HasIndex(user => user.Role, "ux_users_super_admin")
            .IsUnique()
            .HasFilter($"role = '{EnumDatabaseValues.From(UserRole.SuperAdmin)}'");
    }
}
