using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using AppManagers.Shared.Common;
using AppManagers.Shared.Trash;
using CarWash.Application.Trash;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Inventory;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using CarWash.Domain.Trash;
using CarWash.Infrastructure.Queries;
using CarWash.Infrastructure.Repositories.Receivables;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Trash;

/// <summary>Mỗi loại mục gồm những bảng nào, khi nào chưa xoá được, xoá hẳn theo thứ tự nào (F54, mục 4.12).</summary>
internal sealed class TrashRepository(AppDbContext dbContext) : ITrashRepository
{
    private readonly TrashTables<CarWashTrashEntry, CarWashPurgedRow> _tables = new(dbContext);

    public void Add(CarWashTrashEntry entry) => dbContext.Add(entry);

    public async Task<TrashTarget?> LockTargetAsync(TrashKind kind, long entityId, CancellationToken cancellationToken)
    {
        // FOR UPDATE cũng chờ các việc đang ghi dòng trỏ tới mục này (khoá ngoại giữ FOR KEY SHARE)
        FormattableString query = kind switch
        {
            TrashKind.Invoice => $"""
                SELECT invoice_code AS "Name", 1::bigint AS "Uses" FROM orders
                WHERE id = {entityId} AND trash_entry_id IS NULL AND invoice_code IS NOT NULL FOR UPDATE
                """,
            TrashKind.DraftOrder => $"""
                SELECT order_code AS "Name", 1::bigint AS "Uses" FROM orders
                WHERE id = {entityId} AND trash_entry_id IS NULL AND invoice_code IS NULL FOR UPDATE
                """,
            TrashKind.DebtReceipt => $"""
                SELECT code AS "Name", 1::bigint AS "Uses" FROM debt_receipts WHERE id = {entityId} AND trash_entry_id IS NULL FOR UPDATE
                """,
            TrashKind.FundEntry => $"""
                SELECT code AS "Name", 1::bigint AS "Uses" FROM fund_entries WHERE id = {entityId} AND trash_entry_id IS NULL FOR UPDATE
                """,
            TrashKind.StockDocument => $"""
                SELECT code AS "Name", 1::bigint AS "Uses" FROM stock_documents WHERE id = {entityId} AND trash_entry_id IS NULL FOR UPDATE
                """,
            TrashKind.Customer => $"""
                SELECT name AS "Name",
                    (SELECT count(*) FROM orders WHERE customer_id = {entityId}) + (SELECT count(*) FROM debt_receipts WHERE customer_id = {entityId}) AS "Uses"
                FROM customers WHERE id = {entityId} AND trash_entry_id IS NULL FOR UPDATE
                """,
            TrashKind.Product => $"""
                SELECT name AS "Name",
                    (SELECT count(DISTINCT order_id) FROM order_lines WHERE product_id = {entityId})
                    + (SELECT count(DISTINCT stock_document_id) FROM stock_document_lines WHERE product_id = {entityId}) AS "Uses"
                FROM products WHERE id = {entityId} AND trash_entry_id IS NULL FOR UPDATE
                """,
            TrashKind.Category => $"""
                SELECT name AS "Name",
                    (SELECT count(DISTINCT order_id) FROM order_lines WHERE category_id = {entityId} OR parent_category_id = {entityId}) AS "Uses"
                FROM categories WHERE id = {entityId} AND trash_entry_id IS NULL FOR UPDATE
                """,
            TrashKind.Fund => $"""
                SELECT name AS "Name", (SELECT count(*) FROM fund_entries WHERE fund_id = {entityId}) AS "Uses"
                FROM funds WHERE id = {entityId} AND trash_entry_id IS NULL AND kind = 'BANK_ACCOUNT' FOR UPDATE
                """,
            TrashKind.PaymentMethod => $"""
                SELECT name AS "Name",
                    (SELECT count(DISTINCT order_id) FROM payments WHERE payment_method_id = {entityId})
                    + (SELECT count(*) FROM debt_receipts WHERE payment_method_id = {entityId}) AS "Uses"
                FROM payment_methods WHERE id = {entityId} AND trash_entry_id IS NULL FOR UPDATE
                """,
            TrashKind.ExpenseType => $"""
                SELECT name AS "Name", (SELECT count(*) FROM fund_entries WHERE expense_type_id = {entityId}) AS "Uses"
                FROM expense_types WHERE id = {entityId} AND trash_entry_id IS NULL FOR UPDATE
                """,
            _ => throw new InvalidOperationException($"Chưa xoá được loại {kind}."),
        };
        var row = (await dbContext.Database.SqlQuery<TargetRow>(query).ToListAsync(cancellationToken)).SingleOrDefault();
        return row is null ? null : new TrashTarget(row.Name, row.Uses > 0, IsShared(kind) ? row.Uses : 0);
    }

    public Task<string?> FindDeletionObstacleAsync(TrashKind kind, long entityId, CancellationToken cancellationToken) => FirstTextAsync(
        kind switch
        {
            // Bỏ cả phiếu thì mất tiền của hoá đơn khác
            TrashKind.Invoice => $"""
                SELECT 'Phiếu thu nợ ' || receipt.code || ' trả chung cho hoá đơn khác. Xoá hoặc huỷ phiếu đó trước.' AS "Value"
                FROM debt_receipts AS receipt
                WHERE receipt.trash_entry_id IS NULL AND receipt.status = 'ACTIVE'
                    AND EXISTS (SELECT 1 FROM debt_allocations WHERE debt_receipt_id = receipt.id AND order_id = {entityId})
                    AND EXISTS (SELECT 1 FROM debt_allocations WHERE debt_receipt_id = receipt.id AND order_id <> {entityId})
                ORDER BY receipt.id
                """,
            // Huỷ hoá đơn đã hoàn phần tiền này, bỏ phiếu thu nữa là trừ quỹ hai lần
            TrashKind.DebtReceipt => $"""
                SELECT 'Phiếu này đã trừ vào hoá đơn đã huỷ ' || invoice.invoice_code || '. Xoá hoá đơn đó trước.' AS "Value"
                FROM debt_allocations AS allocation
                JOIN debt_receipts AS receipt ON receipt.id = allocation.debt_receipt_id AND receipt.status = 'ACTIVE'
                JOIN orders AS invoice ON invoice.id = allocation.order_id
                WHERE receipt.id = {entityId} AND invoice.status = 'CANCELLED' AND invoice.trash_entry_id IS NULL
                """,
            TrashKind.FundEntry => $"""
                SELECT CASE
                    WHEN order_id IS NOT NULL THEN 'Phiếu này đi theo hoá đơn. Muốn bỏ thì xoá hoá đơn.'
                    WHEN debt_receipt_id IS NOT NULL THEN 'Phiếu này đi theo phiếu thu nợ. Muốn bỏ thì xoá phiếu thu nợ ở trang khách hàng.'
                    ELSE 'Phiếu này đi theo phiếu nhập hàng. Muốn bỏ thì xoá phiếu nhập.' END AS "Value"
                FROM fund_entries WHERE id = {entityId} AND num_nonnulls(order_id, debt_receipt_id, stock_document_id) > 0
                """,
            TrashKind.StockDocument => $"""
                SELECT 'Hàng ' || product.name || ' đã có nhập, bán sau phiếu tồn ban đầu này. Dùng phiếu kiểm kho để sửa số tồn.' AS "Value"
                FROM stock_documents AS document
                JOIN stock_movements AS opening ON opening.stock_document_id = document.id
                JOIN products AS product ON product.id = opening.product_id
                WHERE document.id = {entityId} AND document.kind = 'OPENING'
                    AND EXISTS (SELECT 1 FROM stock_movements AS later WHERE later.product_id = opening.product_id AND later.id > opening.id
                        AND later.stock_document_id IS DISTINCT FROM document.id)
                """,
            TrashKind.Product => $"""
                SELECT 'Hàng còn tồn kho. Kiểm kho về 0 trước.' AS "Value" FROM products WHERE id = {entityId} AND is_stock_tracked AND stock_quantity <> 0
                """,
            TrashKind.Category => $"""
                SELECT 'Danh mục còn danh mục con. Chuyển hoặc xoá danh mục con trước.' AS "Value" FROM categories WHERE parent_id = {entityId} AND trash_entry_id IS NULL
                UNION ALL
                SELECT 'Danh mục còn hàng hoá. Chuyển hoặc xoá hàng hoá trước.' FROM products WHERE category_id = {entityId} AND trash_entry_id IS NULL
                """,
            TrashKind.Fund => $"""
                SELECT 'Đây là tài khoản mặc định. Chọn tài khoản mặc định khác trước.' AS "Value" FROM funds WHERE id = {entityId} AND is_default
                UNION ALL
                SELECT 'Hình thức thanh toán ' || name || ' đang nhận tiền vào tài khoản này. Đổi tài khoản của hình thức đó trước.'
                FROM payment_methods WHERE default_fund_id = {entityId} AND trash_entry_id IS NULL
                UNION ALL
                SELECT 'Tài khoản còn số dư. Chuyển hết sang quỹ khác trước.' FROM funds
                WHERE id = {entityId} AND opening_balance + (
                    SELECT coalesce(sum(CASE direction WHEN 'IN' THEN amount ELSE -amount END), 0) FROM fund_entries
                    WHERE fund_id = {entityId} AND status = 'ACTIVE' AND trash_entry_id IS NULL) <> 0
                """,
            TrashKind.PaymentMethod => $"""
                SELECT 'Đây là hình thức thanh toán cuối cùng đang dùng. Thêm hình thức khác trước.' AS "Value"
                WHERE NOT EXISTS (SELECT 1 FROM payment_methods WHERE id <> {entityId} AND is_active AND trash_entry_id IS NULL)
                """,
            _ => null,
        },
        cancellationToken);

    public async Task<IReadOnlyList<long>> ListCompletedOrderIdsAsync(TrashKind kind, long entityId, CancellationToken cancellationToken) =>
        kind switch
        {
            TrashKind.Invoice => await dbContext.Set<Order>()
                .Where(order => order.Id == entityId && order.Status == OrderStatus.Completed).Select(order => order.Id).ToListAsync(cancellationToken),
            TrashKind.Customer => await dbContext.Set<Order>()
                .Where(order => order.CustomerId == entityId && order.Status == OrderStatus.Completed)
                .OrderBy(order => order.Id).Select(order => order.Id).ToListAsync(cancellationToken),
            _ => [],
        };

    public async Task MarkAsync(CarWashTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var id = entry.EntityId;
        switch (entry.Kind)
        {
            case TrashKind.Invoice:
                await MarkInvoicesAsync(entry.Id, "id = {2}", id, now, cancellationToken);
                break;
            case TrashKind.DraftOrder:
                await _tables.MarkAsync<Order>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case TrashKind.Customer:
                await MarkInvoicesAsync(entry.Id, "customer_id = {2}", id, now, cancellationToken);
                await _tables.MarkAsync<DebtReceipt>(entry.Id, now, "customer_id = {2}", cancellationToken, id);
                await MarkEntriesOfReceiptsAsync(entry.Id, now, cancellationToken);
                await _tables.MarkAsync<Customer>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case TrashKind.DebtReceipt:
                await _tables.MarkAsync<DebtReceipt>(entry.Id, now, "id = {2}", cancellationToken, id);
                await MarkEntriesOfReceiptsAsync(entry.Id, now, cancellationToken);
                break;
            case TrashKind.FundEntry:
                // Chuyển quỹ: hai đầu cùng mã CQ
                await _tables.MarkAsync<FundEntry>(
                    entry.Id, now, "id = {2} OR (kind = 'FUND_TRANSFER' AND code = (SELECT code FROM fund_entries WHERE id = {2}))", cancellationToken, id);
                break;
            case TrashKind.StockDocument:
                await _tables.MarkAsync<StockDocument>(entry.Id, now, "id = {2}", cancellationToken, id);
                await _tables.MarkAsync<FundEntry>(entry.Id, now, "stock_document_id = {2}", cancellationToken, id);
                break;
            case TrashKind.Product:
                await _tables.MarkAsync<Product>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case TrashKind.Category:
                await _tables.MarkAsync<Category>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case TrashKind.Fund:
                await _tables.MarkAsync<Fund>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case TrashKind.PaymentMethod:
                await _tables.MarkAsync<PaymentMethod>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case TrashKind.ExpenseType:
                await _tables.MarkAsync<ExpenseType>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            default:
                throw new InvalidOperationException($"Chưa xoá được loại {entry.Kind}.");
        }
    }

    public async Task<CarWashTrashEntry?> LockEntryAsync(long entryId, CancellationToken cancellationToken) =>
        await dbContext.Set<CarWashTrashEntry>().SingleOrDefaultAsync(entry => entry.Id == entryId, cancellationToken);

    public Task<string?> FindRestoreObstacleAsync(CarWashTrashEntry entry, CancellationToken cancellationToken) => FirstTextAsync(
        $"""
        SELECT 'Khôi phục khách hàng ' || customer.name || ' trước.' AS "Value" FROM customers AS customer
        WHERE customer.trash_entry_id <> {entry.Id} AND (
            EXISTS (SELECT 1 FROM orders WHERE customer_id = customer.id AND trash_entry_id = {entry.Id})
            OR EXISTS (SELECT 1 FROM debt_receipts WHERE customer_id = customer.id AND trash_entry_id = {entry.Id}))
        UNION ALL
        SELECT 'Khôi phục hoá đơn ' || invoice.invoice_code || ' trước.' FROM orders AS invoice
        WHERE invoice.trash_entry_id <> {entry.Id} AND EXISTS (
            SELECT 1 FROM debt_allocations AS allocation JOIN debt_receipts AS receipt ON receipt.id = allocation.debt_receipt_id
            WHERE allocation.order_id = invoice.id AND receipt.trash_entry_id = {entry.Id})
        UNION ALL
        SELECT 'Khôi phục tài khoản ' || fund.name || ' trước, để tiền có chỗ trở lại.' FROM funds AS fund
        WHERE fund.trash_entry_id <> {entry.Id} AND EXISTS (SELECT 1 FROM fund_entries WHERE fund_id = fund.id AND trash_entry_id = {entry.Id})
        UNION ALL
        SELECT 'Khôi phục danh mục ' || category.name || ' trước.' FROM categories AS category
        WHERE category.trash_entry_id <> {entry.Id} AND (
            EXISTS (SELECT 1 FROM products WHERE category_id = category.id AND trash_entry_id = {entry.Id})
            OR EXISTS (SELECT 1 FROM categories AS child WHERE child.parent_id = category.id AND child.trash_entry_id = {entry.Id}))
        UNION ALL
        SELECT 'Khôi phục tài khoản ' || fund.name || ' trước.' FROM funds AS fund
        WHERE fund.trash_entry_id <> {entry.Id} AND EXISTS (SELECT 1 FROM payment_methods WHERE default_fund_id = fund.id AND trash_entry_id = {entry.Id})
        UNION ALL
        SELECT 'Hoá đơn ' || invoice.invoice_code || ' đã được trả bằng phiếu khác, khôi phục thì thu quá số nợ.'
        FROM orders AS invoice
        WHERE invoice.trash_entry_id IS NULL AND invoice.status = 'COMPLETED'
            AND EXISTS (SELECT 1 FROM debt_allocations AS own JOIN debt_receipts AS receipt ON receipt.id = own.debt_receipt_id
                WHERE own.order_id = invoice.id AND receipt.trash_entry_id = {entry.Id} AND receipt.status = 'ACTIVE')
            AND invoice.debt_amount < (
                SELECT sum(allocation.amount) FROM debt_allocations AS allocation JOIN debt_receipts AS receipt ON receipt.id = allocation.debt_receipt_id
                WHERE allocation.order_id = invoice.id AND receipt.status = 'ACTIVE' AND (receipt.trash_entry_id IS NULL OR receipt.trash_entry_id = {entry.Id}))
        UNION ALL
        SELECT 'Hoá đơn ' || invoice.invoice_code || ' đã huỷ sau khi xoá phiếu này, khôi phục thì sai quỹ.'
        FROM orders AS invoice
        WHERE invoice.trash_entry_id IS NULL AND invoice.status = 'CANCELLED' AND EXISTS (
            SELECT 1 FROM debt_allocations AS allocation JOIN debt_receipts AS receipt ON receipt.id = allocation.debt_receipt_id
            WHERE allocation.order_id = invoice.id AND receipt.trash_entry_id = {entry.Id} AND receipt.status = 'ACTIVE')
        UNION ALL
        SELECT 'Hàng ' || product.name || ' đã có nhập, bán sau khi xoá phiếu này. Tạo phiếu kiểm kho thay vì khôi phục.'
        FROM stock_documents AS document
        JOIN stock_document_lines AS line ON line.stock_document_id = document.id
        JOIN products AS product ON product.id = line.product_id
        WHERE document.trash_entry_id = {entry.Id} AND document.kind = 'OPENING' AND EXISTS (
            SELECT 1 FROM stock_movements AS later WHERE later.product_id = product.id AND later.stock_document_id IS DISTINCT FROM document.id
                AND later.id > (SELECT min(id) FROM stock_movements WHERE stock_document_id = document.id))
        """,
        cancellationToken);

    public async Task<IReadOnlyList<long>> ListCompletedOrderIdsInTrashAsync(long entryId, CancellationToken cancellationToken) =>
        await dbContext.Set<Order>()
            .IgnoreQueryFilters()
            .Where(order => EF.Property<long?>(order, TrashModel.TrashEntryId) == entryId && order.Status == OrderStatus.Completed)
            .OrderBy(order => order.Id)
            .Select(order => order.Id)
            .ToListAsync(cancellationToken);

    public Task UnmarkAsync(long entryId, DateTimeOffset now, CancellationToken cancellationToken) => _tables.UnmarkAllAsync(entryId, now, cancellationToken);

    public Task<IReadOnlyList<AffectedRows>> CountRowsAsync(long entryId, CancellationToken cancellationToken) => _tables.CountAsync(entryId, cancellationToken);

    public async Task<BooksSnapshot> MeasureAsync(CancellationToken cancellationToken)
    {
        var funds = await dbContext.Database.SqlQuery<FundRow>($"""
            SELECT fund.id AS "Id", fund.name AS "Name", fund.opening_balance + coalesce((
                SELECT sum(CASE entry.direction WHEN 'IN' THEN entry.amount ELSE -entry.amount END) FROM fund_entries AS entry
                WHERE entry.fund_id = fund.id AND entry.status = 'ACTIVE' AND entry.trash_entry_id IS NULL), 0)::bigint AS "Amount"
            FROM funds AS fund
            """).ToListAsync(cancellationToken);
        var revenue = await dbContext.Database.SqlQuery<MonthRow>($"""
            SELECT to_char(completed_at AT TIME ZONE 'Asia/Ho_Chi_Minh', 'YYYY-MM') AS "Month", sum(amount_due)::bigint AS "Amount"
            FROM orders WHERE status = 'COMPLETED' AND trash_entry_id IS NULL GROUP BY 1
            """).ToListAsync(cancellationToken);
        var debt = await InvoiceDebts.All(dbContext, BusinessLine.CarWash).SumAsync(row => (long?)row.Remaining, cancellationToken) ?? 0;
        var stock = await dbContext.Set<Product>()
            .AsNoTracking()
            .Where(product => product.IsStockTracked)
            .Select(product => new { product.Id, product.Name, product.StockQuantity })
            .ToListAsync(cancellationToken);
        return new BooksSnapshot(
            funds.ToDictionary(row => row.Id, row => new NamedAmount(row.Name, row.Amount)),
            revenue.ToDictionary(row => row.Month, row => row.Amount),
            debt,
            stock.ToDictionary(row => row.Id, row => new NamedQuantity(row.Name, row.StockQuantity)));
    }

    public async Task<(StockDocument Document, IReadOnlyList<StockMovement> Movements)> LoadStockDocumentAsync(
        long stockDocumentId, CancellationToken cancellationToken)
    {
        var document = await dbContext.Set<StockDocument>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(candidate => candidate.Lines.OrderBy(line => line.Id))
            .SingleAsync(candidate => candidate.Id == stockDocumentId, cancellationToken);
        var movements = await dbContext.Set<StockMovement>()
            .AsNoTracking()
            .Where(movement => movement.StockDocumentId == stockDocumentId)
            .OrderBy(movement => movement.Id)
            .ToListAsync(cancellationToken);
        return (document, movements);
    }

    public async Task<IReadOnlyList<long>> ListDependentEntryIdsAsync(long entryId, CancellationToken cancellationToken) =>
        await dbContext.Database.SqlQuery<long>($"""
            SELECT DISTINCT dependent.trash_entry_id AS "Value" FROM (
                SELECT trash_entry_id FROM orders WHERE customer_id IN (SELECT id FROM customers WHERE trash_entry_id = {entryId})
                UNION ALL
                SELECT trash_entry_id FROM debt_receipts WHERE customer_id IN (SELECT id FROM customers WHERE trash_entry_id = {entryId})
                UNION ALL
                SELECT receipt.trash_entry_id FROM debt_receipts AS receipt
                JOIN debt_allocations AS allocation ON allocation.debt_receipt_id = receipt.id
                JOIN orders AS invoice ON invoice.id = allocation.order_id WHERE invoice.trash_entry_id = {entryId}) AS dependent
            WHERE dependent.trash_entry_id IS NOT NULL AND dependent.trash_entry_id <> {entryId}
            """).ToListAsync(cancellationToken);

    public async Task PurgeAsync(CarWashTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken)
    {
        const string InTrash = "trash_entry_id = {0}";
        const string OfOrders = "order_id IN (SELECT id FROM orders WHERE trash_entry_id = {0})";

        // Dòng trỏ tới bảng khác thì xoá trước bảng đó. Biến động kho giữ lại: dòng trừ và dòng cộng bù nhau, bỏ đi thì tồn không khớp lịch sử
        await _tables.PurgeAsync<FundEntry>(InTrash, cancellationToken, entry.Id);
        await PurgeCancelledReceiptsAsync(entry.Id, cancellationToken);
        await _tables.PurgeAsync<DebtAllocation>(
            $"debt_receipt_id IN (SELECT id FROM debt_receipts WHERE {InTrash})", cancellationToken, entry.Id);
        await _tables.PurgeAsync<DebtReceipt>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<PendingOrder>(OfOrders, cancellationToken, entry.Id);
        await _tables.PurgeAsync<Payment>(OfOrders, cancellationToken, entry.Id);
        await _tables.PurgeAsync<OrderLine>(OfOrders, cancellationToken, entry.Id);
        await dbContext.Database.ExecuteSqlAsync($"""
            UPDATE orders SET recreated_from_order_id = NULL, updated_at = {now}
            WHERE recreated_from_order_id IN (SELECT id FROM orders WHERE trash_entry_id = {entry.Id})
            """, cancellationToken);
        await _tables.PurgeAsync<Order>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<StockDocumentLine>(
            $"stock_document_id IN (SELECT id FROM stock_documents WHERE {InTrash})", cancellationToken, entry.Id);
        await _tables.PurgeAsync<StockDocument>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<Customer>(InTrash, cancellationToken, entry.Id);

        await PurgeUnusedSharedItemsAsync(entry.Id, cancellationToken);
        if (await KeepNamesOfUsedItemsAsync(entry.Id, now, cancellationToken) > 0)
        {
            entry.KeepNameOnly(now);
            return;
        }

        await _tables.PurgeAsync<CarWashTrashEntry>("id = {0}", cancellationToken, entry.Id);
        dbContext.Entry(entry).State = EntityState.Detached;
    }

    public async Task<IReadOnlyList<long>> ListExpiredEntryIdsAsync(DateTimeOffset deletedUntil, CancellationToken cancellationToken) =>
        await dbContext.Set<CarWashTrashEntry>()
            .Where(entry => entry.PurgedAt == null && entry.DeletedAt <= deletedUntil)
            .OrderBy(entry => entry.Id)
            .Select(entry => entry.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TrashItem>> ListAsync(DateTimeOffset deletedAfter, CancellationToken cancellationToken)
    {
        // Hàng hoá tự hiện lại khi tồn khác 0 thì lần xoá không còn gì để khôi phục
        var entries = await dbContext.Set<CarWashTrashEntry>()
            .AsNoTracking()
            .Where(entry => entry.PurgedAt == null && entry.DeletedAt > deletedAfter)
            .Where(entry => entry.Kind != TrashKind.Product
                || dbContext.Set<Product>().Any(product => EF.Property<long?>(product, TrashModel.TrashEntryId) == entry.Id))
            .OrderByDescending(entry => entry.DeletedAt)
            .ThenByDescending(entry => entry.Id)
            .ToListAsync(cancellationToken);
        var names = await UserNames.LoadAsync(dbContext, entries.Select(entry => entry.DeletedById), cancellationToken);
        return [.. entries.Select(entry => new TrashItem(
            entry.Id,
            EnumDatabaseValues.From(entry.Kind),
            entry.Name,
            entry.DeletedAt,
            entry.DeletedById is { } userId ? names[userId] : null,
            entry.DeletedAt + TrashEntry.Retention))];
    }

    private static bool IsShared(TrashKind kind) => !kind.IsDocument() && kind != TrashKind.Customer;

    // Hoá đơn kèm phiếu thu nợ chưa huỷ của nó; phiếu trả chung cho hoá đơn khác đã bị chặn trước khi tới đây
    private async Task MarkInvoicesAsync(long entryId, string orderCondition, long id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await _tables.MarkAsync<Order>(entryId, now, orderCondition, cancellationToken, id);
        const string OfMarkedOrders = "SELECT id FROM orders WHERE trash_entry_id = {0}";
        await _tables.MarkAsync<DebtReceipt>(
            entryId,
            now,
            $"id IN (SELECT debt_receipt_id FROM debt_allocations WHERE order_id IN ({OfMarkedOrders}))"
            + $" AND NOT EXISTS (SELECT 1 FROM debt_allocations WHERE debt_receipt_id = debt_receipts.id AND order_id NOT IN ({OfMarkedOrders}))",
            cancellationToken);
        await _tables.MarkAsync<FundEntry>(entryId, now, $"order_id IN ({OfMarkedOrders})", cancellationToken);
        await MarkEntriesOfReceiptsAsync(entryId, now, cancellationToken);
    }

    private Task<int> MarkEntriesOfReceiptsAsync(long entryId, DateTimeOffset now, CancellationToken cancellationToken) =>
        _tables.MarkAsync<FundEntry>(
            entryId, now, "debt_receipt_id IN (SELECT id FROM debt_receipts WHERE trash_entry_id = {0})", cancellationToken);

    // Phiếu đã huỷ từng trả chung nhiều hoá đơn: phiếu ở lại với hoá đơn kia, chỉ bỏ phần trả cho hoá đơn bị xoá
    private Task<int> PurgeCancelledReceiptsAsync(long entryId, CancellationToken cancellationToken) =>
        _tables.PurgeAsync<DebtAllocation>(
            "order_id IN (SELECT id FROM orders WHERE trash_entry_id = {0})"
            + " AND debt_receipt_id IN (SELECT id FROM debt_receipts WHERE trash_entry_id IS DISTINCT FROM {0})",
            cancellationToken,
            entryId);

    private async Task PurgeUnusedSharedItemsAsync(long entryId, CancellationToken cancellationToken)
    {
        const string InTrash = "trash_entry_id = {0} AND ";
        await _tables.PurgeAsync<Product>(
            InTrash + "NOT EXISTS (SELECT 1 FROM order_lines WHERE product_id = products.id)"
            + " AND NOT EXISTS (SELECT 1 FROM stock_document_lines WHERE product_id = products.id)"
            + " AND NOT EXISTS (SELECT 1 FROM stock_movements WHERE product_id = products.id)",
            cancellationToken,
            entryId);
        await _tables.PurgeAsync<Category>(
            InTrash + "NOT EXISTS (SELECT 1 FROM order_lines WHERE category_id = categories.id OR parent_category_id = categories.id)"
            + " AND NOT EXISTS (SELECT 1 FROM products WHERE category_id = categories.id)"
            + " AND NOT EXISTS (SELECT 1 FROM categories AS child WHERE child.parent_id = categories.id)",
            cancellationToken,
            entryId);
        await _tables.PurgeAsync<PaymentMethod>(
            InTrash + "NOT EXISTS (SELECT 1 FROM payments WHERE payment_method_id = payment_methods.id)"
            + " AND NOT EXISTS (SELECT 1 FROM debt_receipts WHERE payment_method_id = payment_methods.id)",
            cancellationToken,
            entryId);
        await _tables.PurgeAsync<ExpenseType>(
            InTrash + "NOT EXISTS (SELECT 1 FROM fund_entries WHERE expense_type_id = expense_types.id)", cancellationToken, entryId);
        await _tables.PurgeAsync<Fund>(
            InTrash + "NOT EXISTS (SELECT 1 FROM fund_entries WHERE fund_id = funds.id)"
            + " AND NOT EXISTS (SELECT 1 FROM payments WHERE fund_id = funds.id)"
            + " AND NOT EXISTS (SELECT 1 FROM debt_receipts WHERE fund_id = funds.id)"
            + " AND NOT EXISTS (SELECT 1 FROM stock_documents WHERE fund_id = funds.id)"
            + " AND NOT EXISTS (SELECT 1 FROM payment_methods WHERE default_fund_id = funds.id)",
            cancellationToken,
            entryId);
    }

    /// <summary>Hoá đơn, phiếu cũ đọc tên từ các dòng này: giữ tên, xoá thông tin riêng.</summary>
    private async Task<int> KeepNamesOfUsedItemsAsync(long entryId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await dbContext.Database.ExecuteSqlAsync($"""
            UPDATE products SET sale_price = 0, cost_price = 0, discount_type = NULL, discount_amount = NULL, discount_percent = NULL,
                image_path = NULL, updated_at = {now} WHERE trash_entry_id = {entryId}
            """, cancellationToken)
        + await dbContext.Database.ExecuteSqlAsync($"UPDATE categories SET updated_at = {now} WHERE trash_entry_id = {entryId}", cancellationToken)
        + await dbContext.Database.ExecuteSqlAsync(
            $"UPDATE payment_methods SET updated_at = {now}, is_active = false WHERE trash_entry_id = {entryId}", cancellationToken)
        + await dbContext.Database.ExecuteSqlAsync(
            $"UPDATE expense_types SET updated_at = {now}, is_active = false WHERE trash_entry_id = {entryId}", cancellationToken)
        + await dbContext.Database.ExecuteSqlAsync(
            $"UPDATE funds SET bank_name = NULL, account_number = NULL, is_active = false, updated_at = {now} WHERE trash_entry_id = {entryId}", cancellationToken);

    private async Task<string?> FirstTextAsync(FormattableString? query, CancellationToken cancellationToken) =>
        query is null ? null : (await dbContext.Database.SqlQuery<string>(query).ToListAsync(cancellationToken)).FirstOrDefault();

    private sealed record TargetRow(string Name, long Uses);

    private sealed record FundRow(long Id, string Name, long Amount);

    private sealed record MonthRow(string Month, long Amount);
}
