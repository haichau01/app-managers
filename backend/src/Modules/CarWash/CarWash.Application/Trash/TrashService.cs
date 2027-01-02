using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using AppManagers.Shared.Trash;
using CarWash.Application.Abstractions;
using CarWash.Application.Catalog;
using CarWash.Application.Inventory;
using CarWash.Application.Sales;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Trash;

namespace CarWash.Application.Trash;

/// <param name="IsAdministrator">Cấp cao nhất hoặc quản trị: xoá được mọi thứ. Chủ tiệm chỉ xoá mục chưa dùng lần nào (bảng 2.2).</param>
public sealed record TrashActor(long UserId, bool IsAdministrator);

/// <summary>
/// Xoá, khôi phục, xoá hẳn mọi mục của rửa xe (F54, mục 4.12). Bảng ảnh hưởng là kết quả làm thử đúng việc đó rồi huỷ, nên không có hai
/// cách tính lệch nhau.
/// </summary>
public sealed class TrashService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    ICarWashRowLocks carWashLocks,
    ITrashRepository trash,
    IProductRepository products,
    IStockMovementRepository movements,
    OrderStock orderStock,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    // Các lần xoá, khôi phục chạy lần lượt: bảng ảnh hưởng đo cả sổ, hai lần chen nhau thì số sai
    private const string LockScope = "car-wash.trash";

    private delegate void WriteLog(string action, string entityType, long entityId, object? oldValues, object? newValues);

    public Task<IReadOnlyList<TrashItem>> ListAsync(CancellationToken cancellationToken) =>
        trash.ListAsync(timeProvider.GetUtcNow() - TrashEntry.Retention, cancellationToken);

    public Task<DeletionImpact> PreviewDeletionAsync(string? kind, long entityId, TrashActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunAndRollBackAsync(transactionToken => DeleteAsync(TrashKinds.ToDomain(kind), entityId, actor, transactionToken), cancellationToken);

    /// <param name="kind">INVOICE, PRODUCT... theo từ vựng.</param>
    /// <param name="confirmedName">Tên hoặc mã người dùng gõ lại; mục chưa dùng thì không cần.</param>
    /// <param name="fingerprint">Dấu của bảng ảnh hưởng người dùng đã xem.</param>
    public Task DeleteAsync(
        string? kind, long entityId, string? confirmedName, string? fingerprint, TrashActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken => DeletionConfirmation.EnsureConfirmed(await DeleteAsync(TrashKinds.ToDomain(kind), entityId, actor, transactionToken), confirmedName, fingerprint),
            cancellationToken);

    public Task<DeletionImpact> PreviewRestoreAsync(long entryId, TrashActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunAndRollBackAsync(transactionToken => RestoreAsync(entryId, actor, transactionToken), cancellationToken);

    public Task RestoreAsync(long entryId, string? fingerprint, TrashActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var impact = await RestoreAsync(entryId, actor, transactionToken);
                DeletionConfirmation.EnsureSeen(impact, fingerprint);
            },
            cancellationToken);

    /// <summary>Xoá hẳn trước hạn, cùng những lần xoá khác dựa vào nó.</summary>
    public Task PurgeAsync(long entryId, string? confirmedName, TrashActor actor, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var entry = await LockEntryAsync(entryId, transactionToken);
                EnsureAllowed(actor, isUsed: true);
                DeletionConfirmation.EnsureSameName(entry.Name, confirmedName);
                await PurgeWithDependentsAsync(entry, auditLogger.Log, transactionToken);
            },
            cancellationToken);

    /// <summary>Xoá hẳn những gì đã ở Thùng rác đủ 30 ngày.</summary>
    public async Task PurgeExpiredAsync(CancellationToken cancellationToken)
    {
        var deletedUntil = timeProvider.GetUtcNow() - TrashEntry.Retention;
        await TrashCleanup.RunEachAsync(
            await trash.ListExpiredEntryIdsAsync(deletedUntil, cancellationToken),
            entryId => unitOfWork.RunInTransactionAsync(
                async transactionToken =>
                {
                    await rowLocks.LockNamedAsync(LockScope, string.Empty, transactionToken);

                    // Xem lại sau khi khoá: có thể vừa được khôi phục, hoặc vừa xoá hẳn theo lần xoá trước
                    if (await trash.LockEntryAsync(entryId, transactionToken) is { PurgedAt: null } entry)
                    {
                        await PurgeWithDependentsAsync(entry, auditLogger.LogBySystem, transactionToken);
                    }
                },
                cancellationToken));
    }

    private async Task<DeletionImpact> DeleteAsync(TrashKind kind, long entityId, TrashActor actor, CancellationToken transactionToken)
    {
        await rowLocks.LockNamedAsync(LockScope, string.Empty, transactionToken);
        var target = await trash.LockTargetAsync(kind, entityId, transactionToken) ?? throw TrashErrors.TargetNotFound();
        EnsureAllowed(actor, target.IsUsed || kind.IsDocument());
        if (await trash.FindDeletionObstacleAsync(kind, entityId, transactionToken) is { } obstacle)
        {
            throw TrashErrors.NotDeletable(obstacle);
        }

        var before = await trash.MeasureAsync(transactionToken);
        var now = timeProvider.GetUtcNow();
        foreach (var orderId in await trash.ListCompletedOrderIdsAsync(kind, entityId, transactionToken))
        {
            await orderStock.PutBackAsync(orderId, now, transactionToken);
        }

        if (kind == TrashKind.StockDocument)
        {
            await ChangeDocumentStockAsync(entityId, isRestoring: false, now, transactionToken);
        }

        var entry = new CarWashTrashEntry(kind, entityId, target.Name, actor.UserId, now);
        trash.Add(entry);
        await unitOfWork.SaveChangesAsync(transactionToken);
        await trash.MarkAsync(entry, now, transactionToken);

        var impact = await ImpactAsync(before, entry, target.IsUsed || kind.IsDocument(), target.KeptDocumentCount, transactionToken);
        auditLogger.Log(TrashAudit.MoveToTrashAction, TrashAudit.TrashEntriesTable, entry.Id, TrashAudit.ValuesOf(entry, impact), null);
        return impact;
    }

    private async Task<DeletionImpact> RestoreAsync(long entryId, TrashActor actor, CancellationToken transactionToken)
    {
        var entry = await LockEntryAsync(entryId, transactionToken);
        var now = timeProvider.GetUtcNow();
        if (entry.IsExpired(now))
        {
            throw TrashErrors.Expired();
        }

        if (await trash.FindRestoreObstacleAsync(entry, transactionToken) is { } obstacle)
        {
            throw TrashErrors.RestoreDependency(obstacle);
        }

        var before = await trash.MeasureAsync(transactionToken);
        var rows = await trash.CountRowsAsync(entryId, transactionToken);
        var orderIds = await trash.ListCompletedOrderIdsInTrashAsync(entryId, transactionToken);
        await trash.UnmarkAsync(entryId, now, transactionToken);
        foreach (var orderId in orderIds)
        {
            await orderStock.TakeOutAgainAsync(orderId, now, transactionToken);
        }

        if (entry.Kind == TrashKind.StockDocument)
        {
            await ChangeDocumentStockAsync(entry.EntityId, isRestoring: true, now, transactionToken);
        }

        await unitOfWork.SaveChangesAsync(transactionToken);
        var target = await trash.LockTargetAsync(entry.Kind, entry.EntityId, transactionToken) ?? throw TrashErrors.EntryNotFound();
        EnsureAllowed(actor, target.IsUsed || entry.Kind.IsDocument());
        var impact = before.CompareWith(
            await trash.MeasureAsync(transactionToken), entry.Name, target.IsUsed || entry.Kind.IsDocument(), target.KeptDocumentCount, rows);
        auditLogger.Log(TrashAudit.RestoreAction, TrashAudit.TrashEntriesTable, entry.Id, null, TrashAudit.ValuesOf(entry, impact));

        // Không còn gì trỏ tới; lần xoá đã ghi ở nhật ký
        await trash.PurgeAsync(entry, now, transactionToken);
        return impact;
    }

    private async Task PurgeWithDependentsAsync(CarWashTrashEntry entry, WriteLog log, CancellationToken transactionToken)
    {
        foreach (var dependentId in await trash.ListDependentEntryIdsAsync(entry.Id, transactionToken))
        {
            if (await trash.LockEntryAsync(dependentId, transactionToken) is { } dependent)
            {
                await PurgeWithDependentsAsync(dependent, log, transactionToken);
            }
        }

        await trash.PurgeAsync(entry, timeProvider.GetUtcNow(), transactionToken);
        log(TrashAudit.PurgeAction, TrashAudit.TrashEntriesTable, entry.Id, new { entry.Kind, entry.Name, entry.DeletedAt }, null);
    }

    private async Task<DeletionImpact> ImpactAsync(
        BooksSnapshot before, CarWashTrashEntry entry, bool isUsed, long keptDocumentCount, CancellationToken transactionToken) =>
        before.CompareWith(
            await trash.MeasureAsync(transactionToken),
            entry.Name,
            isUsed,
            keptDocumentCount,
            await trash.CountRowsAsync(entry.Id, transactionToken));

    private async Task ChangeDocumentStockAsync(long stockDocumentId, bool isRestoring, DateTimeOffset now, CancellationToken transactionToken)
    {
        var (document, recorded) = await trash.LoadStockDocumentAsync(stockDocumentId, transactionToken);
        if (document.Status != DocumentStatus.Active)
        {
            // Phiếu nhập đã huỷ: kho đã trừ lại từ lúc huỷ
            return;
        }

        var productIds = document.Lines.Select(line => line.ProductId).Distinct().ToList();
        await carWashLocks.LockProductsAsync(productIds, transactionToken);
        var productsById = (await products.ListForChangeAsync(productIds, transactionToken)).ToDictionary(product => product.Id);
        var changes = isRestoring ? document.ApplyAgain(productsById, recorded, now) : document.Reverse(productsById, recorded, now);
        foreach (var movement in changes)
        {
            movements.Add(movement);
        }

        await unitOfWork.SaveChangesAsync(transactionToken);
    }

    private async Task<CarWashTrashEntry> LockEntryAsync(long entryId, CancellationToken transactionToken)
    {
        await rowLocks.LockNamedAsync(LockScope, string.Empty, transactionToken);
        return await trash.LockEntryAsync(entryId, transactionToken) is { PurgedAt: null } entry ? entry : throw TrashErrors.EntryNotFound();
    }

    private static void EnsureAllowed(TrashActor actor, bool isUsed)
    {
        if (isUsed && !actor.IsAdministrator)
        {
            throw TrashErrors.DeletionForbidden();
        }
    }
}

internal static class TrashAudit
{
    public const string TrashEntriesTable = "trash_entries";
    public const string MoveToTrashAction = "MOVE_TO_TRASH";
    public const string RestoreAction = "RESTORE_FROM_TRASH";
    public const string PurgeAction = "PURGE_FROM_TRASH";

    public static object ValuesOf(CarWashTrashEntry entry, DeletionImpact impact) => new
    {
        entry.Kind,
        entry.Name,
        RevenueChange = impact.Revenue?.Change,
        FundChange = impact.Funds.Count == 0 ? (long?)null : impact.Funds.Sum(fund => fund.After - fund.Before),
        DebtChange = impact.Debt is { } debt ? debt.After - debt.Before : (long?)null,
    };
}
