using System.IO.Compression;
using System.Text;
using System.Text.Json;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Backup;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace AppManagers.Infrastructure.Backup;

/// <summary>
/// Đưa file vào bảng tạm rồi ghi sang bảng thật, bằng tài khoản ít quyền của app (mục 16.5).
/// Tên bảng, cột trong file phải trùng model EF mới được dùng, nên file lạ không chèn được câu lệnh.
/// </summary>
internal sealed class BackupImporter(AppDbContext dbContext, IEnumerable<BackupModuleData> moduleData) : IBackupImporter
{
    private const string EndOfTable = "\\.";
    private const string IdColumn = "id";

    // Nhiều ảnh CCCD thì một câu lệnh chạy lâu hơn mức 30 giây mặc định
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromHours(1);

    private readonly IReadOnlyList<BackupModuleData> _moduleData = [.. moduleData];

    public async Task<StagedBackup> StageAsync(IReadOnlyList<BackupModule> modules, Stream content, CancellationToken cancellationToken)
    {
        dbContext.Database.SetCommandTimeout(CommandTimeout);

        await using var gzip = new GZipStream(content, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);

        var header = await ReadJsonAsync<BackupHeader>(reader, cancellationToken);
        EnsureUsable(header, modules);

        var rowCounts = new List<long>();
        foreach (var data in _moduleData.Where(data => header.Modules.Contains(data.Module.Name)))
        {
            foreach (var entityType in data.EntityTypesInFile.Select(EntityTypeOf))
            {
                var table = await ReadTableHeaderAsync(reader, data.Module, entityType, cancellationToken);
                rowCounts.Add(modules.Contains(data.Module)
                    ? await StageTableAsync(reader, data.Module, entityType, table.Columns, cancellationToken)
                    : await SkipRowsAsync(reader, cancellationToken));
            }
        }

        var footer = await ReadJsonAsync<BackupFooter>(reader, cancellationToken);
        if (!footer.RowCounts.SequenceEqual(rowCounts) || await reader.ReadLineAsync(cancellationToken) is not null)
        {
            throw new InvalidDataException("Số dòng trong file không khớp dòng cuối file.");
        }

        return new StagedBackup(header.ShopName, header.CreatedAt);
    }

    public async Task<ImportedModule> ImportIntoEmptyModuleAsync(BackupModule backupModule, CancellationToken cancellationToken)
    {
        var data = _moduleData.Single(data => data.Module == backupModule);
        var ownTables = InDependencyOrder(data.EntityTypes.Select(EntityTypeOf));

        // Khoá rồi mới kiểm tra: máy khác ghi vào sau lúc kiểm tra thì phải chờ nạp xong
        await LockAsync(ownTables, cancellationToken);
        await EnsureEmptyAsync(backupModule, ownTables, cancellationToken);
        await EnsureSameShopAsync(backupModule, cancellationToken);
        await EnsureSameAccountsAsync(backupModule, cancellationToken);
        await EndSessionsAsync(data, cancellationToken);

        var shop = EntityTypeOf(typeof(ShopSettings));
        var users = EntityTypeOf(typeof(User));
        var updatedRows = await UpdateOlderAsync(backupModule, shop, cancellationToken) + await UpdateOlderAsync(backupModule, users, cancellationToken);
        long addedRows = await AddMissingAsync(backupModule, shop, cancellationToken) + await AddMissingAsync(backupModule, users, cancellationToken);
        foreach (var table in ownTables)
        {
            addedRows += await AddMissingAsync(backupModule, table, cancellationToken);
            await EnsureSameAsFileAsync(backupModule, table, cancellationToken);
        }

        foreach (var table in ownTables.Append(shop).Append(users))
        {
            await ContinueIdsAsync(table, cancellationToken);
        }

        addedRows += await AddAuditLogsAsync(backupModule, cancellationToken);
        await MergeCountersAsync(backupModule, cancellationToken);
        return new ImportedModule(backupModule.Name, addedRows, updatedRows);
    }

    private void EnsureUsable(BackupHeader header, IReadOnlyList<BackupModule> modules)
    {
        if (header.Format != BackupFileFormat.Name)
        {
            throw new InvalidDataException("Không phải bản sao lưu của app.");
        }

        if (header.Version != BackupFileFormat.Version || header.SchemaVersion != dbContext.Database.GetMigrations().Last())
        {
            throw BackupImportErrors.SchemaMismatch(header.AppVersion);
        }

        if (modules.Any(module => !header.Modules.Contains(module.Name)))
        {
            throw BackupImportErrors.ModuleNotInFile(header.Modules);
        }
    }

    private static async Task<BackupTableHeader> ReadTableHeaderAsync(
        StreamReader reader, BackupModule module, IEntityType entityType, CancellationToken cancellationToken)
    {
        var table = await ReadJsonAsync<BackupTableHeader>(reader, cancellationToken);
        var isExpected = table.Module == module.Name
            && table.Table == DatabaseTables.QualifiedName(entityType)
            && table.Columns.Order(StringComparer.Ordinal).SequenceEqual(ColumnsOf(entityType).Order(StringComparer.Ordinal));
        return isExpected ? table : throw new InvalidDataException("Bảng trong file sai thứ tự hoặc sai cột.");
    }

    private async Task<long> StageTableAsync(
        StreamReader reader, BackupModule module, IEntityType entityType, IReadOnlyList<string> columns, CancellationToken cancellationToken)
    {
        var staged = StagedName(module, entityType);
        await ExecuteAsync(
            $"CREATE TEMP TABLE {staged} (LIKE {DatabaseTables.QualifiedName(entityType)}) ON COMMIT DROP", cancellationToken);

        var connection = (NpgsqlConnection)dbContext.Database.GetDbConnection();
        await using var copy = await connection.BeginTextImportAsync($"COPY {staged} ({Quoted(columns)}) FROM STDIN", cancellationToken);
        long rowCount = 0;
        while (await ReadRowAsync(reader, cancellationToken) is { } row)
        {
            await copy.WriteAsync(row.AsMemory(), cancellationToken);
            await copy.WriteAsync("\n".AsMemory(), cancellationToken);
            rowCount++;
        }

        return rowCount;
    }

    private static async Task<long> SkipRowsAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        long rowCount = 0;
        while (await ReadRowAsync(reader, cancellationToken) is not null)
        {
            rowCount++;
        }

        return rowCount;
    }

    /// <returns>Null khi hết bảng.</returns>
    private static async Task<string?> ReadRowAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        var line = await reader.ReadLineAsync(cancellationToken) ?? throw new InvalidDataException("File bị cắt giữa một bảng.");
        return line == EndOfTable ? null : line;
    }

    private static async Task<TLine> ReadJsonAsync<TLine>(StreamReader reader, CancellationToken cancellationToken)
        where TLine : class
    {
        var line = await reader.ReadLineAsync(cancellationToken) ?? throw new InvalidDataException("File thiếu đuôi.");
        try
        {
            return JsonSerializer.Deserialize<TLine>(line, BackupFileFormat.Json) ?? throw new InvalidDataException("File sai dạng.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("File sai dạng.", exception);
        }
    }

    private async Task LockAsync(IReadOnlyList<IEntityType> ownTables, CancellationToken cancellationToken)
    {
        // App không có quyền khoá bảng chỉ thêm; thêm dòng ở đó luôn phải ghi kèm một bảng bị khoá ở đây
        Type[] sharedTypes = [typeof(ShopSettings), typeof(User), typeof(UserSession), typeof(Device), typeof(Counter)];
        var tables = sharedTypes.Select(EntityTypeOf)
            .Union(ownTables)
            .Select(DatabaseTables.QualifiedName)
            .Except(AppendOnlyTables.In(dbContext.Model));
        await ExecuteAsync($"LOCK TABLE {string.Join(", ", tables)} IN SHARE ROW EXCLUSIVE MODE", cancellationToken);
    }

    private async Task EnsureEmptyAsync(BackupModule module, IReadOnlyList<IEntityType> ownTables, CancellationToken cancellationToken)
    {
        // Đăng nhập xem phần nạp trước là đã có thiết bị, nên thiết bị không tính (mục 4.11, quy tắc 5)
        foreach (var table in ownTables.Where(table => table.ClrType != typeof(Device)))
        {
            if (await CountAsync($"SELECT count(*) AS \"Value\" FROM {DatabaseTables.QualifiedName(table)}", cancellationToken) > 0)
            {
                throw BackupImportErrors.ModuleNotEmpty(module.Name);
            }
        }
    }

    private async Task EnsureSameShopAsync(BackupModule module, CancellationToken cancellationToken)
    {
        var shop = EntityTypeOf(typeof(ShopSettings));
        var otherShops = await ListAsync(
            $"""
            SELECT staged.name AS "Value" FROM {StagedName(module, shop)} AS staged, {DatabaseTables.QualifiedName(shop)} AS existing
            WHERE (existing.id, existing.created_at) <> (staged.id, staged.created_at)
            """,
            cancellationToken);
        if (otherShops.Count > 0)
        {
            throw BackupImportErrors.ShopMismatch(otherShops[0]);
        }
    }

    // Tên đăng nhập không đổi được (T28), nên cùng số mà khác tên là hai người. Chưa có thông tin tiệm là chưa nạp phần nào,
    // vậy mọi tài khoản đang có đều là tạo tay
    private async Task EnsureSameAccountsAsync(BackupModule module, CancellationToken cancellationToken)
    {
        var users = EntityTypeOf(typeof(User));
        var superAdmin = EnumDatabaseValues.From(UserRole.SuperAdmin);
        var mismatched = await ListAsync(
            $"""
            SELECT existing.username AS "Value" FROM {DatabaseTables.QualifiedName(users)} AS existing
            WHERE NOT EXISTS (SELECT 1 FROM {DatabaseTables.QualifiedName(EntityTypeOf(typeof(ShopSettings)))})
               OR EXISTS (
                SELECT 1 FROM {StagedName(module, users)} AS staged
                WHERE (staged.id = existing.id AND (staged.username, staged.created_at) <> (existing.username, existing.created_at))
                   OR (staged.id <> existing.id
                       AND (staged.username = existing.username OR (staged.role = '{superAdmin}' AND existing.role = '{superAdmin}'))))
            ORDER BY existing.id
            """,
            cancellationToken);
        if (mismatched.Count > 0)
        {
            throw BackupImportErrors.AccountsMismatch(mismatched);
        }
    }

    // Mục 4.11, quy tắc 5. Phần có danh sách thiết bị thì lấy thiết bị theo file, nên mọi phiên phải hết
    private async Task EndSessionsAsync(BackupModuleData data, CancellationToken cancellationToken)
    {
        if (data.EntityTypes.Contains(typeof(Device)))
        {
            await dbContext.Set<UserSession>().ExecuteDeleteAsync(cancellationToken);
            await dbContext.Set<Device>().ExecuteDeleteAsync(cancellationToken);
            return;
        }

        var users = EntityTypeOf(typeof(User));
        await ExecuteAsync(
            $"""
            UPDATE {DatabaseTables.QualifiedName(EntityTypeOf(typeof(UserSession)))} SET ended_at = now(), updated_at = now()
            WHERE ended_at IS NULL AND user_id IN (
                SELECT existing.id FROM {DatabaseTables.QualifiedName(users)} AS existing
                JOIN {StagedName(data.Module, users)} AS staged ON staged.id = existing.id AND staged.updated_at > existing.updated_at)
            """,
            cancellationToken);
    }

    // Mục 4.11, quy tắc 6: đã có thì giữ bản có giờ sửa mới hơn
    private Task<int> UpdateOlderAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken)
    {
        var setters = ColumnsOf(table).Where(column => column != IdColumn).Select(column => $"\"{column}\" = staged.\"{column}\"");
        return ExecuteAsync(
            $"""
            UPDATE {DatabaseTables.QualifiedName(table)} AS existing SET {string.Join(", ", setters)}
            FROM {StagedName(module, table)} AS staged
            WHERE staged.id = existing.id AND staged.updated_at > existing.updated_at
            """,
            cancellationToken);
    }

    private Task<int> AddMissingAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken)
    {
        var columns = Quoted(ColumnsOf(table));
        return ExecuteAsync(
            $"""
            INSERT INTO {DatabaseTables.QualifiedName(table)} ({columns})
            SELECT {columns} FROM {StagedName(module, table)}
            ON CONFLICT (id) DO NOTHING
            """,
            cancellationToken);
    }

    // Mục 4.11 bước 4 đòi khớp số dòng, tổng tiền, số dư, công nợ, tồn. Mọi dòng giống hệt file thì các tổng đó cũng khớp.
    // So qua chữ vì kiểu json không so thẳng được
    private async Task EnsureSameAsFileAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken)
    {
        var existing = DatabaseTables.QualifiedName(table);
        var staged = StagedName(module, table);
        var differences = await CountAsync(
            $"""
            SELECT abs((SELECT count(*) FROM {existing}) - (SELECT count(*) FROM {staged})) + (
                SELECT count(*) FROM (
                    SELECT md5(staged_row::text) FROM {staged} AS staged_row
                    EXCEPT
                    SELECT md5(existing_row::text) FROM {existing} AS existing_row) AS missing) AS "Value"
            """,
            cancellationToken);
        if (differences > 0)
        {
            throw new InvalidOperationException($"Nạp xong bảng {existing} không khớp file: lệch {differences} dòng.");
        }
    }

    // Nhật ký giữ cả hai bên. Số đã dùng cho việc khác thì dòng thêm vào nhận số mới (mục 4.11, quy tắc 5)
    private async Task<long> AddAuditLogsAsync(BackupModule module, CancellationToken cancellationToken)
    {
        var table = EntityTypeOf(typeof(AuditLog));
        var addedRows = await AddMissingAsync(module, table, cancellationToken);
        await ContinueIdsAsync(table, cancellationToken);

        var columns = Quoted(ColumnsOf(table).Where(column => column != IdColumn));
        return addedRows + await ExecuteAsync(
            $"""
            INSERT INTO {DatabaseTables.QualifiedName(table)} ({columns})
            SELECT {columns} FROM {StagedName(module, table)} AS staged
            WHERE NOT EXISTS (
                SELECT 1 FROM {DatabaseTables.QualifiedName(table)} AS existing
                WHERE existing.id = staged.id AND existing.created_at = staged.created_at AND existing.action = staged.action)
            ORDER BY staged.id
            """,
            cancellationToken);
    }

    // Mục 4.11, quy tắc 7. Migration đã tạo sẵn bộ đếm với id riêng, nên ghép theo loại mã, không theo id
    private Task<int> MergeCountersAsync(BackupModule module, CancellationToken cancellationToken)
    {
        var table = EntityTypeOf(typeof(Counter));
        return ExecuteAsync(
            $"""
            INSERT INTO {DatabaseTables.QualifiedName(table)} AS existing (prefix, last_value, created_at, updated_at)
            SELECT prefix, last_value, created_at, updated_at FROM {StagedName(module, table)}
            ON CONFLICT (prefix) DO UPDATE SET last_value = excluded.last_value, updated_at = excluded.updated_at
            WHERE excluded.last_value > existing.last_value
            """,
            cancellationToken);
    }

    // Dòng thêm sau phải nhận id tiếp theo id lớn nhất đang có. Bảng trống thì giữ nguyên
    private Task<int> ContinueIdsAsync(IEntityType table, CancellationToken cancellationToken)
    {
        var tableName = DatabaseTables.QualifiedName(table);
        return ExecuteAsync(
            $"SELECT setval(pg_get_serial_sequence('{tableName}', '{IdColumn}'), (SELECT max(id) FROM {tableName}))", cancellationToken);
    }

    /// <summary>Bảng được trỏ tới đứng trước (mục 16.5). Bảng tự trỏ vào mình thì PostgreSQL kiểm tra ở cuối câu lệnh nên không sao.</summary>
    private static List<IEntityType> InDependencyOrder(IEnumerable<IEntityType> tables)
    {
        var remaining = tables.ToList();
        var ordered = new List<IEntityType>(remaining.Count);
        while (remaining.Count > 0)
        {
            var next = remaining.FirstOrDefault(table => !table.GetForeignKeys()
                    .Any(foreignKey => foreignKey.PrincipalEntityType != table && remaining.Contains(foreignKey.PrincipalEntityType)))
                ?? throw new InvalidOperationException("Các bảng trỏ vòng vào nhau, không xếp được thứ tự nạp.");
            ordered.Add(next);
            remaining.Remove(next);
        }

        return ordered;
    }

    private Task<int> ExecuteAsync(string sql, CancellationToken cancellationToken) =>
        dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);

    private Task<long> CountAsync(string sql, CancellationToken cancellationToken) =>
        dbContext.Database.SqlQueryRaw<long>(sql).SingleAsync(cancellationToken);

    private Task<List<string>> ListAsync(string sql, CancellationToken cancellationToken) =>
        dbContext.Database.SqlQueryRaw<string>(sql).ToListAsync(cancellationToken);

    private IEntityType EntityTypeOf(Type type) =>
        dbContext.Model.FindEntityType(type) ?? throw new InvalidOperationException($"{type.Name} chưa có trong AppDbContext.");

    private static string StagedName(BackupModule module, IEntityType entityType) =>
        $"\"staged_{module.Name}_{DatabaseTables.QualifiedName(entityType).Replace("\"", string.Empty, StringComparison.Ordinal)}\"";

    private static IEnumerable<string> ColumnsOf(IEntityType entityType) =>
        entityType.GetProperties().Select(property => property.GetColumnName());

    private static string Quoted(IEnumerable<string> columns) => string.Join(", ", columns.Select(column => $"\"{column}\""));
}
