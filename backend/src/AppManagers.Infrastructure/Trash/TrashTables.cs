using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Common;
using AppManagers.Shared.Trash;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Trash;

/// <summary>
/// Ghi hàng loạt cho Thùng rác của một module: đánh dấu, bỏ đánh dấu, đếm, xoá hẳn. Tên bảng lấy từ model EF và điều kiện viết sẵn trong code,
/// không từ người nhập, nên ghép vào SQL được; giá trị luôn là tham số {0}, {1}.
/// </summary>
public sealed class TrashTables<TEntry, TPurgedRow>(AppDbContext dbContext)
    where TEntry : TrashEntry
    where TPurgedRow : PurgedRow
{
    /// <param name="condition">Điều kiện trên cột của bảng, dùng {2} trở đi cho tham số.</param>
    /// <returns>Số dòng vừa vào Thùng rác; dòng đã ở đó từ lần xoá trước thì giữ nguyên.</returns>
    public Task<int> MarkAsync<TEntity>(long entryId, DateTimeOffset now, string condition, CancellationToken cancellationToken, params object[] values)
        where TEntity : class
    {
        var sql = $"UPDATE {NameOf(typeof(TEntity))} SET trash_entry_id = {{0}}, updated_at = {{1}} WHERE trash_entry_id IS NULL AND ({condition})";
        return dbContext.Database.ExecuteSqlRawAsync(sql, [entryId, now, .. values], cancellationToken);
    }

    public async Task UnmarkAllAsync(long entryId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var table in TrashableTables())
        {
            var sql = $"UPDATE {table.Name} SET trash_entry_id = NULL, updated_at = {{1}} WHERE trash_entry_id = {{0}}";
            await dbContext.Database.ExecuteSqlRawAsync(sql, [entryId, now], cancellationToken);
        }
    }

    public async Task<IReadOnlyList<AffectedRows>> CountAsync(long entryId, CancellationToken cancellationToken)
    {
        var counts = new List<AffectedRows>();
        foreach (var table in TrashableTables())
        {
            var sql = $"SELECT count(*) AS \"Value\" FROM {table.Name} WHERE trash_entry_id = {{0}}";
            var count = (await dbContext.Database.SqlQueryRaw<long>(sql, entryId).ToListAsync(cancellationToken))[0];
            if (count > 0)
            {
                counts.Add(new AffectedRows(table.BareName, count));
            }
        }

        return counts;
    }

    /// <summary>Xoá hẳn và ghi lại dòng nào đã xoá, cho việc nạp bản sao lưu (mục 4.11, quy tắc 4).</summary>
    /// <param name="condition">Dùng {0} trở đi cho tham số.</param>
    public Task<int> PurgeAsync<TEntity>(string condition, CancellationToken cancellationToken, params object[] values)
        where TEntity : class
    {
        var sql = $"""
            WITH gone AS (DELETE FROM {NameOf(typeof(TEntity))} WHERE {condition} RETURNING id, created_at)
            INSERT INTO {NameOf(typeof(TPurgedRow))} (table_name, row_id, row_created_at, created_at)
            SELECT '{BareNameOf(typeof(TEntity))}', id, created_at, now() FROM gone
            """;
        return dbContext.Database.ExecuteSqlRawAsync(sql, values, cancellationToken);
    }

    private IEnumerable<(string Name, string BareName)> TrashableTables() =>
        dbContext.Model.GetEntityTypes()
            .Where(entityType => entityType.GetForeignKeys().Any(foreignKey =>
                foreignKey.PrincipalEntityType.ClrType == typeof(TEntry) && foreignKey.Properties[0].Name == TrashModel.TrashEntryId))
            .Select(entityType => (DatabaseTables.QualifiedName(entityType), BareNameOf(entityType.ClrType)))
            .Order();

    private string NameOf(Type type) =>
        DatabaseTables.QualifiedName(dbContext.Model.FindEntityType(type) ?? throw new InvalidOperationException($"{type.Name} chưa có trong AppDbContext."));

    private string BareNameOf(Type type) => NameOf(type).Split('.')[1].Trim('"');
}
