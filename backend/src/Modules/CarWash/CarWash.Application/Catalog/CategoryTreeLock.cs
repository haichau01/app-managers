using AppManagers.Shared.Abstractions;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

/// <summary>
/// Một khoá cho cả cây danh mục của mảng (bậc 1, kế hoạch bước 8 mục 3), lấy trước khi đọc danh mục để ghi.
/// "Tối đa 2 cấp" và "không trùng tên" phải đọc danh mục khác: không khoá thì máy A đặt X làm con của P cùng lúc
/// máy B thêm con vào X, thành 3 cấp. Thêm, sửa hàng hoá cũng lấy khoá này để không chạy đua với xoá danh mục.
/// Danh mục sửa ít nên chờ nhau không đáng kể.
/// </summary>
public sealed class CategoryTreeLock(IRowLocks rowLocks, ICategoryRepository categories)
{
    private const string TreeLockScope = "car-wash.categories";

    /// <summary>Phải gọi trong <see cref="IUnitOfWork.RunInTransactionAsync{TResult}"/>; khoá giữ đến hết transaction.</summary>
    public async Task<CategoryTree> LockAsync(BusinessLine businessLine, CancellationToken transactionToken)
    {
        await rowLocks.LockNamedAsync(TreeLockScope, businessLine.ToString(), transactionToken);
        return new CategoryTree(await categories.ListForChangeAsync(businessLine, transactionToken));
    }
}
