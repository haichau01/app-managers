using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using CarWash.Domain.Catalog;
using CarWash.Domain.Trash;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Configurations.Catalog;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.IsTrashable<Category, CarWashTrashEntry>();
        // "Danh mục được trỏ tới phải không có cha" cần đọc dòng khác, CHECK không làm được: kiểm tra ở use case
        builder.ToTable("categories", table =>
            table.HasCheckConstraint("ck_categories_not_own_parent", "parent_id IS NULL OR parent_id <> id"));

        builder.Property(category => category.Name).HasMaxLength(Category.MaxNameLength);

        builder.HasOne<Category>().WithMany().HasForeignKey(category => category.ParentId);

        // Không trùng tên trong cùng danh mục cha và mảng, không phân biệt hoa thường (M10);
        // hai danh mục cha (parent_id trống) cũng không được trùng. Tên đứng đầu vì collation chỉ khai cho cột đầu
        builder.HasIndex(category => new { category.Name, category.BusinessLine, category.ParentId })
            .IsUnique()
            .HasFilter("trash_entry_id IS NULL")
            .AreNullsDistinct(false)
            .UseCollation(DatabaseCollations.CaseInsensitive);
    }
}
