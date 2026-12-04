using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Bảng chỉ thêm, không sửa, không xoá (mục 9.3: nhat_ky, bien_dong_kho). Mỗi cấu hình EF tự đánh dấu bảng của mình,
/// để phần chung không phải biết tên bảng của module. Lệnh migrate thu quyền sửa, xoá của app ở các bảng này.
/// </summary>
public static class AppendOnlyTables
{
    private const string AnnotationName = "AppManagers:AppendOnly";

    public static EntityTypeBuilder<TEntity> IsAppendOnly<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class =>
        builder.HasAnnotation(AnnotationName, true);

    public static IReadOnlyList<string> In(IModel model) =>
        [.. model.GetEntityTypes()
            .Where(entityType => entityType.FindAnnotation(AnnotationName)?.Value is true)
            .Select(entityType => entityType.GetTableName()!)
            .Order()];
}
