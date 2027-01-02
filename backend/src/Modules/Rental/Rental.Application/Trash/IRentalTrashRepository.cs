using AppManagers.Shared.Trash;
using Rental.Domain.Trash;

namespace Rental.Application.Trash;

/// <summary>Đọc, ghi cho Thùng rác của khu (PF26). Gọi sau khi đã khoá khu, trừ <see cref="ListAsync"/>.</summary>
public interface IRentalTrashRepository
{
    /// <summary>Trống nếu không có trong khu hoặc đã ở Thùng rác.</summary>
    Task<RentalTrashTarget?> FindTargetAsync(long propertyId, RentalTrashKind kind, long entityId, CancellationToken cancellationToken);

    /// <summary>Lý do chưa xoá được và việc phải làm trước; trống là xoá được.</summary>
    Task<string?> FindDeletionObstacleAsync(RentalTrashKind kind, long entityId, CancellationToken cancellationToken);

    /// <summary>Khu ở đầu kia của phiếu chuyển quỹ; trống khi phiếu chỉ trong một khu.</summary>
    Task<long?> FindCounterpartPropertyIdAsync(long propertyId, long fundEntryId, CancellationToken cancellationToken);

    /// <summary>Chuyển mục và mọi dữ liệu của nó vào Thùng rác; phòng mất hợp đồng đang thuê thì thành trống.</summary>
    Task MarkAsync(RentalTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken);

    Task<RentalTrashEntry?> FindEntryAsync(long propertyId, long entryId, CancellationToken cancellationToken);

    /// <summary>Lý do chưa khôi phục được; trống là được.</summary>
    Task<string?> FindRestoreObstacleAsync(RentalTrashEntry entry, CancellationToken cancellationToken);

    Task UnmarkAsync(RentalTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyList<AffectedRows>> CountRowsAsync(long entryId, CancellationToken cancellationToken);

    /// <summary>Số liệu của khu; quỹ của khu khác ghi kèm tên khu, để thấy cả đầu kia của phiếu chuyển quỹ.</summary>
    Task<BooksSnapshot> MeasureAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Số bản ghi của cả khu theo loại, cho bảng ảnh hưởng khi xoá khu (PF25).</summary>
    Task<IReadOnlyList<AffectedRows>> CountPropertyRowsAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Các lần xoá khác có dữ liệu dựa vào lần xoá này, phải xoá hẳn theo.</summary>
    Task<IReadOnlyList<long>> ListDependentEntryIdsAsync(long entryId, CancellationToken cancellationToken);

    Task PurgeAsync(RentalTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Lần xoá hết hạn của các khu đang dùng; khu trong Thùng rác thì xoá hẳn cùng khu.</summary>
    Task<IReadOnlyList<(long PropertyId, long EntryId)>> ListExpiredAsync(DateTimeOffset deletedUntil, CancellationToken cancellationToken);

    /// <param name="propertyId">Trống là mọi khu đang dùng.</param>
    Task<IReadOnlyList<TrashItem>> ListAsync(long? propertyId, DateTimeOffset deletedAfter, CancellationToken cancellationToken);

    void Add(RentalTrashEntry entry);
}

/// <param name="IsOccupied">Phòng đang có người thuê, hoặc khách đang ở.</param>
public sealed record RentalTrashTarget(string Name, bool IsUsed, long KeptDocumentCount, bool IsOccupied);
