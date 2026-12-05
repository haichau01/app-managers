using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

/// <summary>Chủ tiệm quản lý thư mục ở M10 (F03, F04, F39).</summary>
public sealed class CategoryAdministrationService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    ICategoryRepository categories,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    // Một khoá cho cả cây thư mục của mảng (bậc 1, kế hoạch bước 8 mục 3): "tối đa 2 cấp" và "không trùng tên" phải đọc
    // thư mục khác. Không khoá thì máy A đặt X làm con của P cùng lúc máy B thêm con vào X, thành 3 cấp.
    // Dùng chung cơ chế khoá mã chống trùng; thư mục sửa ít nên chờ nhau không đáng kể
    private const string TreeLockScope = "car-wash.categories";

    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task<IReadOnlyList<CategorySummary>> ListAsync(CancellationToken cancellationToken) =>
        categories.ListSummariesAsync(CurrentBusinessLine, cancellationToken);

    /// <returns>Id của thư mục mới.</returns>
    public Task<long> CreateAsync(string name, long? parentId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var tree = await LockTreeAsync(transactionToken);
                var category = tree.Add(name, parentId, timeProvider.GetUtcNow());
                categories.Add(category);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(
                    CategoryAudit.CreateAction,
                    CategoryAudit.CategoriesTable,
                    category.Id,
                    null,
                    new { category.Name, category.ParentId, ParentName = ParentNameOf(tree, category.ParentId) });
                return category.Id;
            },
            cancellationToken);

    public Task RenameAsync(long categoryId, string name, CancellationToken cancellationToken) =>
        UpdateAsync(categoryId, (tree, now) => tree.Rename(categoryId, name, now), cancellationToken);

    public Task MoveAsync(long categoryId, long? parentId, CancellationToken cancellationToken) =>
        UpdateAsync(categoryId, (tree, now) => tree.MoveTo(categoryId, parentId, now), cancellationToken);

    public Task HideAsync(long categoryId, CancellationToken cancellationToken) =>
        UpdateAsync(categoryId, (tree, now) => tree.Hide(categoryId, now), cancellationToken);

    public Task ShowAsync(long categoryId, CancellationToken cancellationToken) =>
        UpdateAsync(categoryId, (tree, now) => tree.Show(categoryId, now), cancellationToken);

    public Task MoveUpAsync(long categoryId, CancellationToken cancellationToken) =>
        ReorderAsync(categoryId, (tree, now) => tree.MoveUp(categoryId, now), cancellationToken);

    public Task MoveDownAsync(long categoryId, CancellationToken cancellationToken) =>
        ReorderAsync(categoryId, (tree, now) => tree.MoveDown(categoryId, now), cancellationToken);

    /// <summary>
    /// F04: chỉ xoá thư mục chưa từng có hàng bán, không còn thư mục con và sản phẩm. Xoá hẳn dòng vì thư mục không
    /// phải hoá đơn hay phiếu; dòng hàng đã bán giữ bản sao tên thư mục, nhật ký giữ tên.
    /// </summary>
    public Task DeleteAsync(long categoryId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var tree = await LockTreeAsync(transactionToken);
                tree.Get(categoryId);

                // Kiểm tra trước: đã bán thì chuyển con hay sản phẩm đi cũng không xoá được, báo ngay "chỉ ẩn được"
                if (await categories.HasSalesAsync(categoryId, transactionToken))
                {
                    throw CategoryErrors.HasSales();
                }

                var category = tree.GetDeletable(categoryId);
                var productCount = await categories.CountProductsAsync(categoryId, transactionToken);
                if (productCount > 0)
                {
                    throw CategoryErrors.HasProducts(productCount);
                }

                categories.Remove(category);
                auditLogger.Log(
                    CategoryAudit.DeleteAction,
                    CategoryAudit.CategoriesTable,
                    category.Id,
                    new { category.Name, category.ParentId, ParentName = ParentNameOf(tree, category.ParentId) },
                    null);
            },
            cancellationToken);

    // Đổi tên, chuyển thư mục cha, ẩn, hiện: nhật ký ghi trước và sau chỉ các trường đổi
    private Task UpdateAsync(long categoryId, Action<CategoryTree, DateTimeOffset> change, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var tree = await LockTreeAsync(transactionToken);
                var category = tree.Get(categoryId);
                var (oldName, oldParentId, oldIsHidden) = (category.Name, category.ParentId, category.IsHidden);

                change(tree, timeProvider.GetUtcNow());

                var changes = new AuditChanges()
                    .Compare("name", oldName, category.Name)
                    .Compare("parentId", oldParentId, category.ParentId)
                    .Compare("parentName", ParentNameOf(tree, oldParentId), ParentNameOf(tree, category.ParentId))
                    .Compare("isHidden", oldIsHidden, category.IsHidden);
                if (!changes.IsEmpty)
                {
                    auditLogger.Log(CategoryAudit.UpdateAction, CategoryAudit.CategoriesTable, category.Id, changes.OldValues, changes.NewValues);
                }
            },
            cancellationToken);

    private Task ReorderAsync(long categoryId, Func<CategoryTree, DateTimeOffset, SortOrderChange?> move, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var tree = await LockTreeAsync(transactionToken);
                if (move(tree, timeProvider.GetUtcNow()) is not { } change)
                {
                    return;
                }

                auditLogger.Log(
                    CategoryAudit.ReorderAction,
                    CategoryAudit.CategoriesTable,
                    categoryId,
                    new { SortOrder = change.OldSortOrder },
                    new { SortOrder = change.NewSortOrder });
            },
            cancellationToken);

    // Nhật ký ghi cả tên thư mục cha để màn nhật ký đọc được; id giữ để tra cứu khi tên đã đổi
    private static string? ParentNameOf(CategoryTree tree, long? parentId) => parentId is { } id ? tree.Get(id).Name : null;

    private async Task<CategoryTree> LockTreeAsync(CancellationToken transactionToken)
    {
        await rowLocks.LockIdempotencyKeyAsync(TreeLockScope, CurrentBusinessLine.ToString(), transactionToken);
        return new CategoryTree(await categories.ListForChangeAsync(CurrentBusinessLine, transactionToken));
    }
}
