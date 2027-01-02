using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Trash;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Trash;

/// <summary>Cấu hình EF chung của Thùng rác, để mọi bảng xoá được khai giống nhau (mục 4.12).</summary>
public static class TrashModel
{
    public const string TrashEntryId = "TrashEntryId";

    /// <summary>
    /// Bảng có dòng vào Thùng rác được: thêm cột trash_entry_id. Dùng cho mục dùng chung (hàng hoá, quỹ...): phiếu cũ vẫn phải đọc được tên,
    /// nên chỗ chọn, chỗ liệt kê tự bỏ bằng <see cref="NotInTrash"/>.
    /// </summary>
    public static EntityTypeBuilder<TEntity> IsTrashable<TEntity, TEntry>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class
        where TEntry : TrashEntry
    {
        builder.Property<long?>(TrashEntryId);
        builder.HasOne<TEntry>().WithMany().HasForeignKey(TrashEntryId);
        return builder;
    }

    /// <summary>
    /// Như <see cref="IsTrashable"/>, và mọi truy vấn tự bỏ dòng trong Thùng rác: dùng cho hoá đơn, phiếu, phòng. SQL viết tay phải tự lọc;
    /// chỗ cần thấy (chống gửi lại) dùng IgnoreQueryFilters.
    /// </summary>
    public static EntityTypeBuilder<TEntity> IsHiddenInTrash<TEntity, TEntry>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class
        where TEntry : TrashEntry
    {
        builder.IsTrashable<TEntity, TEntry>();
        builder.HasQueryFilter(entity => EF.Property<long?>(entity, TrashEntryId) == null);
        return builder;
    }

    public static IQueryable<TEntity> NotInTrash<TEntity>(this IQueryable<TEntity> entities)
        where TEntity : class =>
        entities.Where(entity => EF.Property<long?>(entity, TrashEntryId) == null);

    public static void ConfigureTrashEntry<TEntry>(this EntityTypeBuilder<TEntry> builder)
        where TEntry : TrashEntry
    {
        builder.Property(entry => entry.Name).HasMaxLength(TrashEntry.MaxNameLength);
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.DeletedById);
        builder.HasIndex(entry => entry.DeletedAt);
    }

    public static void ConfigurePurgedRow<TRow>(this EntityTypeBuilder<TRow> builder)
        where TRow : PurgedRow
    {
        builder.Property(row => row.TableName).HasMaxLength(PurgedRow.MaxTableNameLength);
        builder.HasIndex(row => new { row.TableName, row.RowId });
    }
}
