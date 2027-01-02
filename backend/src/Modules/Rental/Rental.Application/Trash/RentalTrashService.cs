using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using AppManagers.Shared.Trash;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Common;
using Rental.Application.Records;
using Rental.Domain.Common;
using Rental.Domain.Trash;

namespace Rental.Application.Trash;

/// <summary>
/// Xoá, khôi phục, xoá hẳn mọi mục của một khu (PF26, mục 4.12). Bảng ảnh hưởng là kết quả làm thử đúng việc đó rồi huỷ. Khoá khu là khoá
/// mọi dữ liệu của khu. Quản lý khu chỉ xoá, khôi phục mục chưa dùng lần nào (bảng 17.2).
/// </summary>
public sealed class RentalTrashService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    IRentalTrashRepository trash,
    IPropertyRepository properties,
    IPropertyQueries propertyQueries,
    ICurrentUser currentUser,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    /// <summary>Thùng rác của một khu.</summary>
    public async Task<IReadOnlyList<TrashItem>> ListAsync(long propertyId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await trash.ListAsync(propertyId, OldestRestorable(), cancellationToken);
    }

    /// <summary>Mọi khu đang dùng (PM14); endpoint chỉ cho cấp cao nhất và quản trị.</summary>
    public Task<IReadOnlyList<TrashItem>> ListAllAsync(CancellationToken cancellationToken) =>
        trash.ListAsync(propertyId: null, OldestRestorable(), cancellationToken);

    public Task<DeletionImpact> PreviewDeletionAsync(long propertyId, string? kind, long entityId, CancellationToken cancellationToken) =>
        unitOfWork.RunAndRollBackAsync(transactionToken => DeleteAsync(propertyId, kind, entityId, transactionToken), cancellationToken);

    public Task DeleteAsync(
        long propertyId, string? kind, long entityId, string? confirmedName, string? fingerprint, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken => DeletionConfirmation.EnsureConfirmed(
                await DeleteAsync(propertyId, kind, entityId, transactionToken), confirmedName, fingerprint),
            cancellationToken);

    public Task<DeletionImpact> PreviewRestoreAsync(long propertyId, long entryId, CancellationToken cancellationToken) =>
        unitOfWork.RunAndRollBackAsync(transactionToken => RestoreAsync(propertyId, entryId, transactionToken), cancellationToken);

    public Task RestoreAsync(long propertyId, long entryId, string? fingerprint, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken => DeletionConfirmation.EnsureSeen(await RestoreAsync(propertyId, entryId, transactionToken), fingerprint),
            cancellationToken);

    /// <summary>Xoá hẳn trước hạn, cùng những lần xoá khác dựa vào nó.</summary>
    public Task PurgeAsync(long propertyId, long entryId, string? confirmedName, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var entry = await GetEntryAsync(propertyId, entryId, transactionToken);
                await EnsureAllowedAsync(isUsed: true, transactionToken);
                DeletionConfirmation.EnsureSameName(entry.Name, confirmedName);
                await PurgeWithDependentsAsync(entry, CurrentUserId(), transactionToken);
            },
            cancellationToken);

    /// <summary>Xoá hẳn những gì đã ở Thùng rác đủ 30 ngày; nhật ký ghi tên người đã bấm xoá.</summary>
    public async Task PurgeExpiredAsync(CancellationToken cancellationToken)
    {
        await TrashCleanup.RunEachAsync(
            await trash.ListExpiredAsync(OldestRestorable(), cancellationToken),
            expired => unitOfWork.RunInTransactionAsync(
                async transactionToken =>
                {
                    // Khu vừa vào Thùng rác thì các mục xoá hẳn cùng khu
                    var (propertyId, entryId) = expired;
                    if (await properties.FindForUpdateAsync(propertyId, transactionToken) is not null
                        && await trash.FindEntryAsync(propertyId, entryId, transactionToken) is { PurgedAt: null } entry)
                    {
                        await PurgeWithDependentsAsync(entry, entry.DeletedById, transactionToken);
                    }
                },
                cancellationToken));
    }

    /// <summary>Ảnh hưởng khi xoá cả khu (PF25): mọi số liệu của khu về 0.</summary>
    public async Task<DeletionImpact> PreviewPropertyDeletionAsync(long propertyId, CancellationToken cancellationToken)
    {
        var property = await propertyQueries.FindAsync(propertyId, cancellationToken) ?? throw RentalErrors.PropertyNotFound();
        var before = await trash.MeasureAsync(propertyId, cancellationToken);
        var nothing = new BooksSnapshot(
            before.Funds.ToDictionary(fund => fund.Key, fund => fund.Value with { Amount = 0 }),
            new Dictionary<string, long>(),
            Debt: 0,
            new Dictionary<long, NamedQuantity>());
        var rooms = await propertyQueries.ListRoomsAsync(propertyId, cancellationToken);
        return before.CompareWith(
            nothing,
            property.Code,
            isUsed: true,
            keptDocumentCount: 0,
            await trash.CountPropertyRowsAsync(propertyId, cancellationToken),
            isOccupied: rooms.Any(room => room.Lease is not null));
    }

    private async Task<DeletionImpact> DeleteAsync(long propertyId, string? kindName, long entityId, CancellationToken transactionToken)
    {
        // Quyền vào khu kiểm tra trước mọi thứ khác: khu của người khác luôn là 404
        await access.LockForWriteAsync(propertyId, transactionToken);
        var kind = EnumNames.Parse<RentalTrashKind>(kindName, "loại mục");
        var target = await trash.FindTargetAsync(propertyId, kind, entityId, transactionToken) ?? throw TrashErrors.TargetNotFound();
        var isUsed = target.IsUsed || IsDocument(kind);
        await EnsureAllowedAsync(isUsed, transactionToken);
        if (await trash.FindDeletionObstacleAsync(kind, entityId, transactionToken) is { } obstacle)
        {
            throw TrashErrors.NotDeletable(obstacle);
        }

        var before = await trash.MeasureAsync(propertyId, transactionToken);
        var now = timeProvider.GetUtcNow();
        var entry = new RentalTrashEntry(propertyId, kind, entityId, target.Name, CurrentUserId(), now);
        trash.Add(entry);
        await unitOfWork.SaveChangesAsync(transactionToken);
        await trash.MarkAsync(entry, now, transactionToken);
        var impact = before.CompareWith(
            await trash.MeasureAsync(propertyId, transactionToken),
            target.Name,
            isUsed,
            target.KeptDocumentCount,
            await trash.CountRowsAsync(entry.Id, transactionToken),
            target.IsOccupied);
        auditLogger.Log(propertyId, RentalAudit.MoveToTrash, RentalAudit.TrashEntriesTable, entry.Id, ValuesOf(entry, impact), null);
        return impact;
    }

    private async Task<DeletionImpact> RestoreAsync(long propertyId, long entryId, CancellationToken transactionToken)
    {
        await access.LockForWriteAsync(propertyId, transactionToken);
        var entry = await GetEntryAsync(propertyId, entryId, transactionToken);

        var now = timeProvider.GetUtcNow();
        if (entry.IsExpired(now))
        {
            throw TrashErrors.Expired();
        }

        if (await trash.FindRestoreObstacleAsync(entry, transactionToken) is { } obstacle)
        {
            throw TrashErrors.RestoreDependency(obstacle);
        }

        var before = await trash.MeasureAsync(propertyId, transactionToken);
        var rows = await trash.CountRowsAsync(entryId, transactionToken);
        await trash.UnmarkAsync(entry, now, transactionToken);
        var target = await trash.FindTargetAsync(propertyId, entry.Kind, entry.EntityId, transactionToken) ?? throw TrashErrors.EntryNotFound();
        var isUsed = target.IsUsed || IsDocument(entry.Kind);
        await EnsureAllowedAsync(isUsed, transactionToken);
        var impact = before.CompareWith(
            await trash.MeasureAsync(propertyId, transactionToken), entry.Name, isUsed, target.KeptDocumentCount, rows, target.IsOccupied);
        auditLogger.Log(propertyId, RentalAudit.RestoreFromTrash, RentalAudit.TrashEntriesTable, entry.Id, null, ValuesOf(entry, impact));

        // Không còn gì trỏ tới; lần xoá đã ghi ở nhật ký
        await trash.PurgeAsync(entry, now, transactionToken);
        return impact;
    }

    private async Task PurgeWithDependentsAsync(RentalTrashEntry entry, long? userId, CancellationToken transactionToken)
    {
        foreach (var dependentId in await trash.ListDependentEntryIdsAsync(entry.Id, transactionToken))
        {
            if (await trash.FindEntryAsync(entry.PropertyId, dependentId, transactionToken) is { } dependent)
            {
                await PurgeWithDependentsAsync(dependent, userId, transactionToken);
            }
        }

        await trash.PurgeAsync(entry, timeProvider.GetUtcNow(), transactionToken);

        // Phòng xoá trước khi có Thùng rác không ghi người xoá; lần xoá đó đã có trong nhật ký
        if (userId is { } id)
        {
            auditLogger.LogOnBehalfOf(
                id, entry.PropertyId, RentalAudit.PurgeFromTrash, RentalAudit.TrashEntriesTable, entry.Id, new { entry.Kind, entry.Name, entry.DeletedAt }, null);
        }
    }

    private async Task<RentalTrashEntry> GetEntryAsync(long propertyId, long entryId, CancellationToken transactionToken) =>
        await trash.FindEntryAsync(propertyId, entryId, transactionToken) is { PurgedAt: null } entry ? entry : throw TrashErrors.EntryNotFound();

    private async Task EnsureAllowedAsync(bool isUsed, CancellationToken transactionToken)
    {
        if (isUsed && !await access.IsSuperAdminAsync(transactionToken))
        {
            throw TrashErrors.DeletionForbidden();
        }
    }

    private DateTimeOffset OldestRestorable() => timeProvider.GetUtcNow() - TrashEntry.Retention;

    private long CurrentUserId() => currentUser.UserId ?? throw new InvalidOperationException("Chỉ xoá, khôi phục từ app khi đã đăng nhập.");

    private static bool IsDocument(RentalTrashKind kind) => kind is RentalTrashKind.Bill or RentalTrashKind.FundEntry;

    private static object ValuesOf(RentalTrashEntry entry, DeletionImpact impact) => new
    {
        entry.Kind,
        entry.Name,
        RevenueChange = impact.Revenue?.Change,
        FundChange = impact.Funds.Count == 0 ? (long?)null : impact.Funds.Sum(fund => fund.After - fund.Before),
        DebtChange = impact.Debt is { } debt ? debt.After - debt.Before : (long?)null,
    };
}
