using AppManagers.Shared.Trash;
using CarWash.Domain.Inventory;
using CarWash.Domain.Trash;

namespace CarWash.Application.Trash;

/// <summary>Đọc, ghi cho Thùng rác (F54). Mọi hàm gọi trong transaction.</summary>
public interface ITrashRepository
{
    /// <summary>Khoá mục theo thứ tự ở docs/code-conventions.md rồi đọc; trống nếu không có hoặc đã ở Thùng rác.</summary>
    Task<TrashTarget?> LockTargetAsync(TrashKind kind, long entityId, CancellationToken cancellationToken);

    /// <summary>Lý do chưa xoá được và việc phải làm trước; trống là xoá được.</summary>
    Task<string?> FindDeletionObstacleAsync(TrashKind kind, long entityId, CancellationToken cancellationToken);

    /// <summary>Hoá đơn đang tính sẽ mất theo, để cộng hàng trở lại kho.</summary>
    Task<IReadOnlyList<long>> ListCompletedOrderIdsAsync(TrashKind kind, long entityId, CancellationToken cancellationToken);

    /// <summary>Chuyển mục và mọi dữ liệu của nó vào Thùng rác.</summary>
    Task MarkAsync(CarWashTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken);

    Task<CarWashTrashEntry?> LockEntryAsync(long entryId, CancellationToken cancellationToken);

    /// <summary>Lý do chưa khôi phục được; trống là được.</summary>
    Task<string?> FindRestoreObstacleAsync(CarWashTrashEntry entry, CancellationToken cancellationToken);

    /// <summary>Hoá đơn đang tính nằm trong lần xoá này.</summary>
    Task<IReadOnlyList<long>> ListCompletedOrderIdsInTrashAsync(long entryId, CancellationToken cancellationToken);

    Task UnmarkAsync(long entryId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyList<AffectedRows>> CountRowsAsync(long entryId, CancellationToken cancellationToken);

    Task<BooksSnapshot> MeasureAsync(CancellationToken cancellationToken);

    /// <summary>Phiếu kho kể cả trong Thùng rác, có dòng hàng, và các biến động đã ghi của nó.</summary>
    Task<(StockDocument Document, IReadOnlyList<StockMovement> Movements)> LoadStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken);

    /// <summary>Các lần xoá khác có dữ liệu dựa vào lần xoá này, phải xoá hẳn theo.</summary>
    Task<IReadOnlyList<long>> ListDependentEntryIdsAsync(long entryId, CancellationToken cancellationToken);

    /// <summary>Xoá hẳn. Mục dùng chung còn phiếu cũ thì chỉ giữ lại tên.</summary>
    Task PurgeAsync(CarWashTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyList<long>> ListExpiredEntryIdsAsync(DateTimeOffset deletedUntil, CancellationToken cancellationToken);

    Task<IReadOnlyList<TrashItem>> ListAsync(DateTimeOffset deletedAfter, CancellationToken cancellationToken);

    void Add(CarWashTrashEntry entry);
}

/// <param name="Name">Mã hoá đơn, mã phiếu hoặc tên; cũng là chữ phải gõ lại.</param>
/// <param name="IsUsed">Đã có dữ liệu liên quan.</param>
/// <param name="KeptDocumentCount">Mục dùng chung: số hoá đơn, phiếu được giữ nguyên.</param>
public sealed record TrashTarget(string Name, bool IsUsed, long KeptDocumentCount);
