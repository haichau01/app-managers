using AppManagers.Infrastructure.Persistence;
using CarWash.Domain.Cashbook;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Cashbook;

internal sealed class FundConfiguration : IEntityTypeConfiguration<Fund>
{
    public void Configure(EntityTypeBuilder<Fund> builder)
    {
        // "Tối đa một tài khoản mặc định": quỹ tiền mặt không làm tài khoản mặc định
        builder.ToTable("funds", table =>
            table.HasCheckConstraint("ck_funds_default_is_bank_account", "NOT is_default OR kind = 'BANK_ACCOUNT'"));

        builder.Property(fund => fund.Name).HasMaxLength(Fund.MaxNameLength);
        builder.Property(fund => fund.BankName).HasMaxLength(100);
        builder.Property(fund => fund.AccountNumber).HasMaxLength(30);

        // Đúng một quỹ tiền mặt cho mỗi mảng kinh doanh (mục 9.3). Ràng buộc chặn quỹ thứ hai; "ít nhất một" do dữ liệu ban đầu (9.5).
        // Hai chỉ mục cùng cột phải đặt tên riêng, nếu không EF gộp làm một và chỉ giữ cấu hình sau
        builder.HasIndex(fund => fund.BusinessLine, "ux_funds_business_line_cash")
            .IsUnique()
            .HasFilter("kind = 'CASH'");
        // Tên gợi nhớ không trùng trong mảng, không phân biệt hoa thường (M13)
        builder.HasIndex(fund => new { fund.Name, fund.BusinessLine }, "ux_funds_name_business_line")
            .IsUnique()
            .UseCollation(DatabaseCollations.CaseInsensitive);
        builder.HasIndex(fund => fund.BusinessLine, "ux_funds_business_line_default")
            .IsUnique()
            .HasFilter("is_default");
    }
}
