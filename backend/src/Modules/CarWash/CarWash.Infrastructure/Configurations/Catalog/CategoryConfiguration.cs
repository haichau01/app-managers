using CarWash.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Catalog;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        // "Thư mục được trỏ tới phải không có cha" cần đọc dòng khác, CHECK không làm được: kiểm tra ở Domain
        builder.ToTable("categories", table =>
            table.HasCheckConstraint("ck_categories_not_own_parent", "parent_id IS NULL OR parent_id <> id"));

        builder.Property(category => category.Name).HasMaxLength(Category.MaxNameLength);

        builder.HasOne<Category>().WithMany().HasForeignKey(category => category.ParentId);

        // Không trùng tên trong cùng thư mục cha và mảng; hai thư mục cha (parent_id trống) cũng không được trùng
        builder.HasIndex(category => new { category.BusinessLine, category.ParentId, category.Name })
            .IsUnique()
            .AreNullsDistinct(false);
    }
}
