using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Trash;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Common;
using Rental.Application.Trash;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;
using Rental.Domain.Trash;

namespace Rental.Infrastructure.Trash;

/// <summary>Mỗi loại mục của khu gồm những bảng nào, khi nào chưa xoá được, xoá hẳn theo thứ tự nào (PF26, mục 4.12).</summary>
internal sealed class RentalTrashRepository(AppDbContext dbContext) : IRentalTrashRepository
{
    private const string OfMarkedLeases = "lease_id IN (SELECT id FROM rental.leases WHERE trash_entry_id = {0})";

    private readonly TrashTables<RentalTrashEntry, RentalPurgedRow> _tables = new(dbContext);

    public void Add(RentalTrashEntry entry) => dbContext.Add(entry);

    public async Task<RentalTrashTarget?> FindTargetAsync(
        long propertyId, RentalTrashKind kind, long entityId, CancellationToken cancellationToken)
    {
        FormattableString query = kind switch
        {
            RentalTrashKind.Room => $"""
                SELECT room.code AS "Name", (SELECT count(*) FROM rental.leases WHERE room_id = room.id) AS "Uses",
                    EXISTS (SELECT 1 FROM rental.leases WHERE room_id = room.id AND status = 'ACTIVE' AND trash_entry_id IS NULL) AS "IsOccupied"
                FROM rental.rooms AS room WHERE room.id = {entityId} AND room.property_id = {propertyId} AND room.trash_entry_id IS NULL
                """,
            RentalTrashKind.Tenant => $"""
                SELECT tenant.full_name AS "Name",
                    (SELECT count(*) FROM rental.leases WHERE main_tenant_id = tenant.id)
                    + (SELECT count(*) FROM rental.lease_occupants WHERE tenant_id = tenant.id) AS "Uses",
                    EXISTS (SELECT 1 FROM rental.leases AS lease WHERE lease.status = 'ACTIVE' AND lease.trash_entry_id IS NULL
                        AND (lease.main_tenant_id = tenant.id
                            OR EXISTS (SELECT 1 FROM rental.lease_occupants WHERE lease_id = lease.id AND tenant_id = tenant.id))) AS "IsOccupied"
                FROM rental.tenants AS tenant WHERE tenant.id = {entityId} AND tenant.property_id = {propertyId} AND tenant.trash_entry_id IS NULL
                """,
            RentalTrashKind.Bill => $"""
                SELECT bill.code AS "Name", 1::bigint AS "Uses", false AS "IsOccupied" FROM rental.bills AS bill
                JOIN rental.leases AS lease ON lease.id = bill.lease_id JOIN rental.rooms AS room ON room.id = lease.room_id
                WHERE bill.id = {entityId} AND room.property_id = {propertyId} AND bill.trash_entry_id IS NULL
                """,
            RentalTrashKind.FundEntry => $"""
                SELECT entry.code AS "Name", 1::bigint AS "Uses", false AS "IsOccupied" FROM rental.fund_entries AS entry
                JOIN rental.funds AS fund ON fund.id = entry.fund_id
                WHERE entry.id = {entityId} AND fund.property_id = {propertyId} AND entry.trash_entry_id IS NULL
                """,
            RentalTrashKind.Fund => $"""
                SELECT name AS "Name", (SELECT count(*) FROM rental.fund_entries WHERE fund_id = {entityId}) AS "Uses", false AS "IsOccupied"
                FROM rental.funds WHERE id = {entityId} AND property_id = {propertyId} AND kind = 'BANK_ACCOUNT' AND trash_entry_id IS NULL
                """,
            RentalTrashKind.ServiceFee => $"""
                SELECT name AS "Name", (SELECT count(*) FROM rental.lease_service_fees WHERE service_fee_id = {entityId}) AS "Uses", false AS "IsOccupied"
                FROM rental.service_fees WHERE id = {entityId} AND property_id = {propertyId} AND trash_entry_id IS NULL
                """,
            _ => throw new InvalidOperationException($"Chưa xoá được loại {kind}."),
        };
        var row = (await dbContext.Database.SqlQuery<TargetRow>(query).ToListAsync(cancellationToken)).SingleOrDefault();
        var isShared = kind is RentalTrashKind.Fund;
        return row is null ? null : new RentalTrashTarget(row.Name, row.Uses > 0, isShared ? row.Uses : 0, row.IsOccupied);
    }

    public Task<string?> FindDeletionObstacleAsync(RentalTrashKind kind, long entityId, CancellationToken cancellationToken) => FirstTextAsync(
        kind switch
        {
            // Bỏ cả phiếu thì mất tiền của hoá đơn khác; khách trả phòng rồi thì cọc đã quyết toán theo các hoá đơn
            RentalTrashKind.Bill => $"""
                SELECT 'Khách đã trả phòng nên không xoá riêng hoá đơn được. Mở phòng và chọn Huỷ trả phòng trước, hoặc xoá cả phòng.' AS "Value"
                FROM rental.bills AS bill JOIN rental.leases AS lease ON lease.id = bill.lease_id WHERE bill.id = {entityId} AND lease.status <> 'ACTIVE'
                UNION ALL
                SELECT 'Phiếu thu ' || entry.code || ' trả chung cho hoá đơn khác. Xoá hoặc huỷ phiếu đó trước.' FROM rental.fund_entries AS entry
                WHERE entry.status = 'ACTIVE' AND entry.trash_entry_id IS NULL
                    AND EXISTS (SELECT 1 FROM rental.bill_allocations WHERE fund_entry_id = entry.id AND bill_id = {entityId})
                    AND EXISTS (SELECT 1 FROM rental.bill_allocations WHERE fund_entry_id = entry.id AND bill_id <> {entityId})
                """,
            RentalTrashKind.FundEntry => $"""
                SELECT 'Phiếu này đi cùng lần trả phòng. Mở phòng và chọn Huỷ trả phòng trước.' AS "Value"
                FROM rental.fund_entries AS entry JOIN rental.leases AS lease ON lease.id = entry.lease_id
                WHERE entry.id = {entityId} AND entry.status = 'ACTIVE'
                    AND (entry.kind = 'RENT_OUT' OR (entry.kind IN ('RENT_IN', 'DEPOSIT_IN') AND lease.status = 'ENDED'))
                UNION ALL
                SELECT 'Tiền cọc này đã trả lại khách. Xoá phiếu trả cọc trước.'
                FROM rental.fund_entries AS entry
                WHERE entry.id = {entityId} AND entry.status = 'ACTIVE' AND entry.kind = 'DEPOSIT_IN' AND entry.amount > (
                    SELECT sum(CASE other.direction WHEN 'IN' THEN other.amount ELSE -other.amount END) FROM rental.fund_entries AS other
                    WHERE other.lease_id = entry.lease_id AND other.kind IN ('DEPOSIT_IN', 'DEPOSIT_OUT') AND other.status = 'ACTIVE' AND other.trash_entry_id IS NULL)
                """,
            RentalTrashKind.Fund => $"""
                SELECT 'Tài khoản còn số dư. Chuyển hết sang quỹ khác trước.' AS "Value" FROM rental.funds
                WHERE id = {entityId} AND opening_balance + (
                    SELECT coalesce(sum(CASE direction WHEN 'IN' THEN amount ELSE -amount END), 0) FROM rental.fund_entries
                    WHERE fund_id = {entityId} AND status = 'ACTIVE' AND trash_entry_id IS NULL) <> 0
                """,
            _ => null,
        },
        cancellationToken);

    public async Task<long?> FindCounterpartPropertyIdAsync(long propertyId, long fundEntryId, CancellationToken cancellationToken) =>
        (await dbContext.Database.SqlQuery<long>($"""
            SELECT fund.property_id AS "Value" FROM rental.fund_entries AS entry
            JOIN rental.fund_entries AS other ON other.id = entry.counterpart_entry_id
            JOIN rental.funds AS fund ON fund.id = other.fund_id
            WHERE entry.id = {fundEntryId} AND fund.property_id <> {propertyId}
            """).ToListAsync(cancellationToken)).Cast<long?>().SingleOrDefault();

    public async Task MarkAsync(RentalTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var id = entry.EntityId;
        switch (entry.Kind)
        {
            case RentalTrashKind.Room:
                await MarkLeasesAsync(entry.Id, "room_id = {2}", id, now, cancellationToken);

                // Khách chỉ ở phòng này mất theo; người từng ở phòng khác thì còn
                await _tables.MarkAsync<Tenant>(
                    entry.Id,
                    now,
                    $"id IN ({TenantsOf("trash_entry_id = {0}")}) AND id NOT IN ({TenantsOf("trash_entry_id IS DISTINCT FROM {0}")})",
                    cancellationToken);
                await _tables.MarkAsync<Room>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case RentalTrashKind.Tenant:
                await MarkLeasesAsync(entry.Id, "main_tenant_id = {2}", id, now, cancellationToken);
                await dbContext.Database.ExecuteSqlAsync($"""
                    UPDATE rental.rooms SET status = 'VACANT', updated_at = {now}
                    WHERE id IN (SELECT room_id FROM rental.leases WHERE trash_entry_id = {entry.Id} AND status = 'ACTIVE')
                    """, cancellationToken);
                await _tables.MarkAsync<Tenant>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case RentalTrashKind.Bill:
                await _tables.MarkAsync<Bill>(entry.Id, now, "id = {2}", cancellationToken, id);
                await _tables.MarkAsync<FundEntry>(
                    entry.Id,
                    now,
                    "status = 'ACTIVE' AND id IN (SELECT fund_entry_id FROM rental.bill_allocations WHERE bill_id = {2})",
                    cancellationToken,
                    id);
                break;
            case RentalTrashKind.FundEntry:
                await _tables.MarkAsync<FundEntry>(entry.Id, now, "id = {2} OR counterpart_entry_id = {2}", cancellationToken, id);
                break;
            case RentalTrashKind.Fund:
                await _tables.MarkAsync<Fund>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            case RentalTrashKind.ServiceFee:
                await _tables.MarkAsync<ServiceFee>(entry.Id, now, "id = {2}", cancellationToken, id);
                break;
            default:
                throw new InvalidOperationException($"Chưa xoá được loại {entry.Kind}.");
        }
    }

    public Task<RentalTrashEntry?> FindEntryAsync(long propertyId, long entryId, CancellationToken cancellationToken) =>
        dbContext.Set<RentalTrashEntry>().SingleOrDefaultAsync(entry => entry.Id == entryId && entry.PropertyId == propertyId, cancellationToken);

    public Task<string?> FindRestoreObstacleAsync(RentalTrashEntry entry, CancellationToken cancellationToken) => FirstTextAsync(
        $"""
        SELECT 'Khôi phục phòng ' || room.code || ' trước.' AS "Value" FROM rental.leases AS lease JOIN rental.rooms AS room ON room.id = lease.room_id
        WHERE lease.trash_entry_id = {entry.Id} AND room.trash_entry_id <> {entry.Id}
        UNION ALL
        SELECT 'Khôi phục khách ' || tenant.full_name || ' trước.' FROM rental.leases AS lease JOIN rental.tenants AS tenant ON tenant.id = lease.main_tenant_id
        WHERE lease.trash_entry_id = {entry.Id} AND tenant.trash_entry_id <> {entry.Id}
        UNION ALL
        SELECT 'Phòng ' || room.code || ' đang có người khác thuê hoặc đang sửa. Để phòng trống rồi khôi phục lại.'
        FROM rental.leases AS lease JOIN rental.rooms AS room ON room.id = lease.room_id
        WHERE lease.trash_entry_id = {entry.Id} AND lease.status = 'ACTIVE' AND room.trash_entry_id IS NULL AND room.status <> 'VACANT'
        UNION ALL
        SELECT 'Hợp đồng của hoá đơn, phiếu này đã xoá. Khôi phục khách hoặc phòng trước.' FROM rental.leases AS lease
        WHERE lease.trash_entry_id <> {entry.Id} AND (
            EXISTS (SELECT 1 FROM rental.bills WHERE lease_id = lease.id AND trash_entry_id = {entry.Id})
            OR EXISTS (SELECT 1 FROM rental.fund_entries WHERE lease_id = lease.id AND trash_entry_id = {entry.Id}))
        UNION ALL
        SELECT 'Khách đã trả phòng, tiền cọc đã quyết toán. Mở phòng và chọn Huỷ trả phòng trước.' FROM rental.leases AS lease
        WHERE lease.trash_entry_id IS NULL AND lease.status <> 'ACTIVE' AND (
            EXISTS (SELECT 1 FROM rental.bills WHERE lease_id = lease.id AND trash_entry_id = {entry.Id})
            OR EXISTS (SELECT 1 FROM rental.fund_entries WHERE lease_id = lease.id AND trash_entry_id = {entry.Id} AND status = 'ACTIVE' AND kind <> 'DEPOSIT_OUT'))
        UNION ALL
        SELECT 'Khôi phục tài khoản ' || fund.name || ' trước, để tiền có chỗ trở lại.' FROM rental.funds AS fund
        WHERE fund.trash_entry_id <> {entry.Id} AND EXISTS (SELECT 1 FROM rental.fund_entries WHERE fund_id = fund.id AND trash_entry_id = {entry.Id})
        UNION ALL
        SELECT 'Phòng đã có hoá đơn khác của tháng này. Xoá hoặc huỷ hoá đơn đó trước.' FROM rental.bills AS deleted
        JOIN rental.bills AS other ON other.lease_id = deleted.lease_id AND other.period = deleted.period AND other.status = 'ACTIVE' AND other.trash_entry_id IS NULL
        WHERE deleted.trash_entry_id = {entry.Id} AND deleted.status = 'ACTIVE'
        UNION ALL
        SELECT 'Hợp đồng hoặc chỉ số đã sửa sau khi xoá, hoá đơn cũ không còn đúng. Vào Chốt chỉ số để tạo hoá đơn mới.' FROM rental.bills AS bill
        JOIN rental.leases AS lease ON lease.id = bill.lease_id AND lease.trash_entry_id IS NULL
        JOIN rental.meter_readings AS reading ON reading.lease_id = bill.lease_id
        WHERE bill.trash_entry_id = {entry.Id} AND bill.status = 'ACTIVE' AND reading.updated_at > {entry.DeletedAt}
            AND (reading.kind = 'MOVE_IN' OR reading.period <= bill.period)
        UNION ALL
        SELECT 'Khôi phục hoá đơn ' || bill.code || ' trước.' FROM rental.bills AS bill
        JOIN rental.bill_allocations AS allocation ON allocation.bill_id = bill.id JOIN rental.fund_entries AS entry ON entry.id = allocation.fund_entry_id
        WHERE entry.trash_entry_id = {entry.Id} AND entry.status = 'ACTIVE' AND bill.trash_entry_id <> {entry.Id}
        UNION ALL
        SELECT 'Hoá đơn ' || bill.code || ' đã huỷ hoặc đã được trả bằng phiếu khác, khôi phục thì thu quá số nợ.' FROM rental.bills AS bill
        WHERE bill.trash_entry_id IS NULL
            AND EXISTS (SELECT 1 FROM rental.bill_allocations AS own JOIN rental.fund_entries AS entry ON entry.id = own.fund_entry_id
                WHERE own.bill_id = bill.id AND entry.trash_entry_id = {entry.Id} AND entry.status = 'ACTIVE')
            AND (bill.status <> 'ACTIVE' OR bill.total_amount < (
                SELECT sum(allocation.amount) FROM rental.bill_allocations AS allocation JOIN rental.fund_entries AS entry ON entry.id = allocation.fund_entry_id
                WHERE allocation.bill_id = bill.id AND entry.status = 'ACTIVE' AND entry.direction = 'IN'
                    AND (entry.trash_entry_id IS NULL OR entry.trash_entry_id = {entry.Id})))
        UNION ALL
        SELECT 'Khách đã đóng cọc bằng phiếu khác, khôi phục thì cọc nhiều hơn hợp đồng.' FROM rental.leases AS lease
        WHERE lease.trash_entry_id IS NULL
            AND EXISTS (SELECT 1 FROM rental.fund_entries WHERE lease_id = lease.id AND trash_entry_id = {entry.Id} AND kind = 'DEPOSIT_IN' AND status = 'ACTIVE')
            AND lease.deposit_amount < (
                SELECT sum(CASE direction WHEN 'IN' THEN amount ELSE -amount END) FROM rental.fund_entries
                WHERE lease_id = lease.id AND kind IN ('DEPOSIT_IN', 'DEPOSIT_OUT') AND status = 'ACTIVE' AND (trash_entry_id IS NULL OR trash_entry_id = {entry.Id}))
        """,
        cancellationToken);

    public async Task UnmarkAsync(RentalTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (entry.Kind == RentalTrashKind.Tenant)
        {
            await dbContext.Database.ExecuteSqlAsync($"""
                UPDATE rental.rooms SET status = 'OCCUPIED', updated_at = {now}
                WHERE id IN (SELECT room_id FROM rental.leases WHERE trash_entry_id = {entry.Id} AND status = 'ACTIVE')
                """, cancellationToken);
        }

        await _tables.UnmarkAllAsync(entry.Id, now, cancellationToken);
    }

    public Task<IReadOnlyList<AffectedRows>> CountRowsAsync(long entryId, CancellationToken cancellationToken) => _tables.CountAsync(entryId, cancellationToken);

    public async Task<BooksSnapshot> MeasureAsync(long propertyId, CancellationToken cancellationToken)
    {
        var funds = await dbContext.Database.SqlQuery<FundRow>($"""
            SELECT fund.id AS "Id", CASE WHEN fund.property_id = {propertyId} THEN fund.name ELSE property.name || ' · ' || fund.name END AS "Name",
                fund.opening_balance + coalesce((
                    SELECT sum(CASE entry.direction WHEN 'IN' THEN entry.amount ELSE -entry.amount END) FROM rental.fund_entries AS entry
                    WHERE entry.fund_id = fund.id AND entry.status = 'ACTIVE' AND entry.trash_entry_id IS NULL), 0)::bigint AS "Amount"
            FROM rental.funds AS fund JOIN rental.properties AS property ON property.id = fund.property_id
            """).ToListAsync(cancellationToken);
        var revenue = await dbContext.Database.SqlQuery<MonthRow>($"""
            SELECT to_char(bill.period, 'YYYY-MM') AS "Month", sum(bill.total_amount)::bigint AS "Amount" FROM rental.bills AS bill
            JOIN rental.leases AS lease ON lease.id = bill.lease_id JOIN rental.rooms AS room ON room.id = lease.room_id
            WHERE room.property_id = {propertyId} AND bill.status = 'ACTIVE' AND bill.trash_entry_id IS NULL GROUP BY 1
            """).ToListAsync(cancellationToken);
        var debt = await (
            from balance in BillBalances.Of(dbContext)
            join lease in dbContext.Set<Lease>() on balance.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where room.PropertyId == propertyId
            select (long?)balance.DebtAmount).SumAsync(cancellationToken) ?? 0;
        return new BooksSnapshot(
            funds.ToDictionary(row => row.Id, row => new NamedAmount(row.Name, row.Amount)),
            revenue.ToDictionary(row => row.Month, row => row.Amount),
            debt,
            new Dictionary<long, NamedQuantity>());
    }

    public async Task<IReadOnlyList<AffectedRows>> CountPropertyRowsAsync(long propertyId, CancellationToken cancellationToken)
    {
        var rooms = dbContext.Set<Room>().Where(room => room.PropertyId == propertyId).Select(room => room.Id);
        var leases = dbContext.Set<Lease>().Where(lease => rooms.Contains(lease.RoomId)).Select(lease => lease.Id);
        var funds = dbContext.Set<Fund>().Where(fund => fund.PropertyId == propertyId).Select(fund => fund.Id);
        AffectedRows[] counts =
        [
            new("bills", await dbContext.Set<Bill>().LongCountAsync(bill => leases.Contains(bill.LeaseId), cancellationToken)),
            new("fund_entries", await dbContext.Set<FundEntry>().LongCountAsync(entry => funds.Contains(entry.FundId), cancellationToken)),
            new("leases", await leases.LongCountAsync(cancellationToken)),
            new("rooms", await rooms.LongCountAsync(cancellationToken)),
            new("tenants", await dbContext.Set<Tenant>().LongCountAsync(tenant => tenant.PropertyId == propertyId, cancellationToken)),
        ];
        return [.. counts.Where(row => row.Count > 0)];
    }

    public async Task<IReadOnlyList<long>> ListDependentEntryIdsAsync(long entryId, CancellationToken cancellationToken) =>
        await dbContext.Database.SqlQuery<long>($"""
            SELECT DISTINCT dependent.trash_entry_id AS "Value" FROM (
                SELECT trash_entry_id FROM rental.leases
                WHERE room_id IN (SELECT id FROM rental.rooms WHERE trash_entry_id = {entryId})
                    OR main_tenant_id IN (SELECT id FROM rental.tenants WHERE trash_entry_id = {entryId})
                UNION ALL
                SELECT trash_entry_id FROM rental.bills WHERE lease_id IN (SELECT id FROM rental.leases WHERE trash_entry_id = {entryId})
                UNION ALL
                SELECT trash_entry_id FROM rental.fund_entries WHERE lease_id IN (SELECT id FROM rental.leases WHERE trash_entry_id = {entryId})
                UNION ALL
                SELECT entry.trash_entry_id FROM rental.fund_entries AS entry
                JOIN rental.bill_allocations AS allocation ON allocation.fund_entry_id = entry.id
                JOIN rental.bills AS bill ON bill.id = allocation.bill_id WHERE bill.trash_entry_id = {entryId}) AS dependent
            WHERE dependent.trash_entry_id IS NOT NULL AND dependent.trash_entry_id <> {entryId}
            """).ToListAsync(cancellationToken);

    public async Task PurgeAsync(RentalTrashEntry entry, DateTimeOffset now, CancellationToken cancellationToken)
    {
        const string InTrash = "trash_entry_id = {0}";
        const string OfBills = "bill_id IN (SELECT id FROM rental.bills WHERE trash_entry_id = {0})";
        const string OfTenants = "tenant_id IN (SELECT id FROM rental.tenants WHERE trash_entry_id = {0})";

        // Dòng trỏ tới bảng khác thì xoá trước bảng đó
        await _tables.PurgeAsync<BillAllocation>(
            OfBills + " OR fund_entry_id IN (SELECT id FROM rental.fund_entries WHERE trash_entry_id = {0})", cancellationToken, entry.Id);
        await _tables.PurgeAsync<DepositDeduction>(OfMarkedLeases, cancellationToken, entry.Id);
        await _tables.PurgeAsync<FundEntry>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<BillLine>(OfBills, cancellationToken, entry.Id);
        await dbContext.Database.ExecuteSqlAsync($"""
            UPDATE rental.bills SET replaced_bill_id = NULL, updated_at = {now}
            WHERE replaced_bill_id IN (SELECT id FROM rental.bills WHERE trash_entry_id = {entry.Id}) AND trash_entry_id IS DISTINCT FROM {entry.Id}
            """, cancellationToken);
        await _tables.PurgeAsync<Bill>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<MeterReading>(OfMarkedLeases, cancellationToken, entry.Id);
        await _tables.PurgeAsync<LeaseServiceFee>(
            OfMarkedLeases + " OR service_fee_id IN (SELECT id FROM rental.service_fees WHERE trash_entry_id = {0})", cancellationToken, entry.Id);
        await _tables.PurgeAsync<LeaseOccupant>($"{OfMarkedLeases} OR {OfTenants}", cancellationToken, entry.Id);
        await _tables.PurgeAsync<Lease>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<TenantDocument>(OfTenants, cancellationToken, entry.Id);
        await _tables.PurgeAsync<Tenant>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<ServiceFee>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<Room>(InTrash, cancellationToken, entry.Id);
        await _tables.PurgeAsync<Fund>(
            InTrash + " AND NOT EXISTS (SELECT 1 FROM rental.fund_entries WHERE fund_id = funds.id)", cancellationToken, entry.Id);

        // Tài khoản còn phiếu cũ: giữ tên, xoá thông tin riêng
        var keptFunds = await dbContext.Database.ExecuteSqlAsync($"""
            UPDATE rental.funds SET bank_name = NULL, account_number = NULL, is_active = false, updated_at = {now} WHERE trash_entry_id = {entry.Id}
            """, cancellationToken);
        if (keptFunds > 0)
        {
            entry.KeepNameOnly(now);
            return;
        }

        await _tables.PurgeAsync<RentalTrashEntry>("id = {0}", cancellationToken, entry.Id);
        dbContext.Entry(entry).State = EntityState.Detached;
    }

    public async Task<IReadOnlyList<(long PropertyId, long EntryId)>> ListExpiredAsync(DateTimeOffset deletedUntil, CancellationToken cancellationToken)
    {
        var rows = await EntriesInUse()
            .Where(entry => entry.DeletedAt <= deletedUntil)
            .OrderBy(entry => entry.Id)
            .Select(entry => new { entry.PropertyId, entry.Id })
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => (row.PropertyId, row.Id))];
    }

    public async Task<IReadOnlyList<TrashItem>> ListAsync(long? propertyId, DateTimeOffset deletedAfter, CancellationToken cancellationToken)
    {
        var rows = await (
            from entry in EntriesInUse()
            join property in dbContext.Set<Property>() on entry.PropertyId equals property.Id
            where entry.DeletedAt > deletedAfter && (propertyId == null || entry.PropertyId == propertyId)
            orderby entry.DeletedAt descending, entry.Id descending
            select new
            {
                Entry = entry,
                PropertyName = property.Name,
                User = dbContext.Set<User>().Where(user => user.Id == entry.DeletedById)
                    .Select(user => new { user.LastName, user.FirstName }).FirstOrDefault(),
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => new TrashItem(
            row.Entry.Id,
            EnumNames.Of(row.Entry.Kind),
            row.Entry.Name,
            row.Entry.DeletedAt,
            row.User is null ? null : User.ComposeFullName(row.User.LastName, row.User.FirstName),
            row.Entry.DeletedAt + TrashEntry.Retention,
            row.Entry.PropertyId,
            row.PropertyName))];
    }

    private IQueryable<RentalTrashEntry> EntriesInUse() =>
        dbContext.Set<RentalTrashEntry>().Where(entry => entry.PurgedAt == null
            && dbContext.Set<Property>().Any(property => property.Id == entry.PropertyId && property.DeletedAt == null));

    private async Task MarkLeasesAsync(long entryId, string condition, long id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await _tables.MarkAsync<Lease>(entryId, now, condition, cancellationToken, id);
        await _tables.MarkAsync<Bill>(entryId, now, OfMarkedLeases, cancellationToken);
        await _tables.MarkAsync<FundEntry>(entryId, now, OfMarkedLeases, cancellationToken);
    }

    private static string TenantsOf(string leaseCondition) =>
        $"SELECT main_tenant_id FROM rental.leases WHERE {leaseCondition}"
        + $" UNION SELECT tenant_id FROM rental.lease_occupants WHERE lease_id IN (SELECT id FROM rental.leases WHERE {leaseCondition})";

    private async Task<string?> FirstTextAsync(FormattableString? query, CancellationToken cancellationToken) =>
        query is null ? null : (await dbContext.Database.SqlQuery<string>(query).ToListAsync(cancellationToken)).FirstOrDefault();

    private sealed record TargetRow(string Name, long Uses, bool IsOccupied);

    private sealed record FundRow(long Id, string Name, long Amount);

    private sealed record MonthRow(string Month, long Amount);
}
