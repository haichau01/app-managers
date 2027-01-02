using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Backup;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AppManagers.Infrastructure.Backup;

/// <summary>Đưa từng bảng lên đúng như bảng tạm: thêm dòng thiếu, sửa dòng cũ hơn, xoá dòng đã bị xoá (mục 4.11, quy tắc 2 và 4).</summary>
internal sealed partial class BackupImporter
{
    private async Task MakeSameAsFileAsync(BackupModuleData data, IReadOnlyList<IEntityType> tables, CancellationToken cancellationToken)
    {
        // Người gọi đã so file, nên dòng file không có chắc chắn là đã xoá
        var deletableTables = tables
            .Where(table => data.DeletableOwner is not null || data.DeletableTypes.Contains(table.ClrType))
            .Reverse()
            .ToList();
        var remaining = long.MaxValue;
        while (remaining > 0)
        {
            foreach (var table in tables)
            {
                await FillWhenEmptyAsync(data.Module, table, cancellationToken);
                await ApplyPendingRowsAsync(data.Module, table, cancellationToken);
            }

            foreach (var table in deletableTables)
            {
                await DeleteRowsNotInFileAsync(data.Module, table, cancellationToken);
            }

            var left = await CountRemainingAsync(data.Module, tables, deletableTables, cancellationToken);
            if (left >= remaining)
            {
                // Ví dụ hai danh mục đổi tên cho nhau: không dòng nào ghi trước được. Không nạp, dữ liệu như cũ
                throw new InvalidOperationException($"Còn {left} dòng của phần {data.Module.Name} không ghi được vì vướng nhau.");
            }

            remaining = left;
        }
    }

    // Máy chủ còn trống thì ghi cả bảng một lần, nhanh hơn nhiều so với từng dòng
    private Task<int> FillWhenEmptyAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken)
    {
        var columns = Quoted(ColumnsOf(table));
        var existing = DatabaseTables.QualifiedName(table);
        return ExecuteAsync(
            $"""
            INSERT INTO {existing} ({columns})
            SELECT {columns} FROM {StagedName(module, table)} WHERE NOT EXISTS (SELECT 1 FROM {existing})
            """,
            cancellationToken);
    }

    // Ghi từng dòng, dòng vướng ràng buộc thì để lượt sau: ví dụ tài khoản mặc định mới phải chờ tài khoản cũ bỏ mặc định,
    // và thứ tự đúng thì tuỳ dữ liệu nên không biết trước
    private Task<int> ApplyPendingRowsAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken)
    {
        var columns = ColumnsOf(table).ToList();
        var existing = DatabaseTables.QualifiedName(table);
        var staged = StagedName(module, table);
        return ExecuteAsync(
            $"""
            DO $$
            DECLARE pending record;
            BEGIN
                FOR pending IN SELECT staged.id AS row_id, existing.id IS NULL AS is_missing {FromPending(module, table)} ORDER BY staged.id LOOP
                    BEGIN
                        IF pending.is_missing THEN
                            INSERT INTO {existing} ({Quoted(columns)})
                            SELECT {Quoted(columns)} FROM {staged} AS staged WHERE staged.id = pending.row_id;
                        ELSE
                            UPDATE {existing} AS existing SET {SetFromStaged(columns)}
                            FROM {staged} AS staged WHERE staged.id = pending.row_id AND existing.id = pending.row_id;
                        END IF;
                    EXCEPTION WHEN unique_violation OR foreign_key_violation THEN
                        NULL;
                    END;
                END LOOP;
            END $$
            """,
            cancellationToken);
    }

    private Task<int> DeleteRowsNotInFileAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken) =>
        ExecuteAsync(
            $"""
            DO $$
            DECLARE removed record;
            BEGIN
                -- Xoá cả bảng một lần trước: hai dòng của một lần chuyển quỹ trỏ vào nhau nên không xoá từng dòng được
                BEGIN
                    DELETE FROM {DatabaseTables.QualifiedName(table)} AS removed_row WHERE removed_row.id IN (SELECT existing.id {FromRowsNotInFile(module, table)});
                EXCEPTION WHEN foreign_key_violation THEN
                    NULL;
                END;
                FOR removed IN SELECT existing.id AS row_id {FromRowsNotInFile(module, table)} LOOP
                    BEGIN
                        DELETE FROM {DatabaseTables.QualifiedName(table)} AS existing WHERE existing.id = removed.row_id;
                    EXCEPTION WHEN foreign_key_violation THEN
                        NULL;
                    END;
                END LOOP;
            END $$
            """,
            cancellationToken);

    private async Task<long> CountRemainingAsync(
        BackupModule module, IReadOnlyList<IEntityType> tables, IReadOnlyList<IEntityType> deletableTables, CancellationToken cancellationToken)
    {
        var remaining = 0L;
        foreach (var table in tables)
        {
            remaining += await CountAsync(CountPendingSql(module, table, "true"), cancellationToken);
        }

        foreach (var table in deletableTables)
        {
            remaining += await CountAsync($"SELECT count(*) AS \"Value\" {FromRowsNotInFile(module, table)}", cancellationToken);
        }

        return remaining;
    }

    private static string CountPendingSql(BackupModule module, IEntityType table, string condition) =>
        $"SELECT count(*) AS \"Value\" {FromPending(module, table)} AND ({condition})";

    // Bảng không có giờ sửa thì dòng không bao giờ đổi, chỉ có thêm
    private static string FromPending(BackupModule module, IEntityType table)
    {
        var isDifferent = HasUpdatedAt(table) ? "OR existing.updated_at <> staged.updated_at" : string.Empty;
        return $"""
            FROM {StagedName(module, table)} AS staged
            LEFT JOIN {DatabaseTables.QualifiedName(table)} AS existing ON existing.id = staged.id
            WHERE (existing.id IS NULL {isDifferent})
            """;
    }

    private static string FromRowsNotInFile(BackupModule module, IEntityType table) =>
        $"""
        FROM {DatabaseTables.QualifiedName(table)} AS existing
        WHERE NOT EXISTS (SELECT 1 FROM {StagedName(module, table)} AS staged WHERE staged.id = existing.id)
        """;

    private static string SetFromStaged(IEnumerable<string> columns) =>
        string.Join(", ", columns.Where(column => column != IdColumn).Select(column => $"\"{column}\" = staged.\"{column}\""));

    private static bool HasUpdatedAt(IEntityType table) => ColumnsOf(table).Contains(UpdatedAtColumn);
}
