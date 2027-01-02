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
internal sealed partial class BackupImporter(AppDbContext dbContext, IEnumerable<BackupModuleData> moduleData) : IBackupImporter
{
    private const string EndOfTable = "\\.";
    private const string IdColumn = "id";
    private const string UpdatedAtColumn = "updated_at";

    // Nhiều ảnh CCCD thì một câu lệnh chạy lâu hơn mức 30 giây mặc định
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromHours(1);

    private readonly IReadOnlyList<BackupModuleData> _moduleData = [.. moduleData];

    public async Task<StagedBackup> StageAsync(IReadOnlyList<BackupModule>? modules, Stream content, CancellationToken cancellationToken)
    {
        dbContext.Database.SetCommandTimeout(CommandTimeout);

        await using var gzip = new GZipStream(content, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);

        var header = await ReadJsonAsync<BackupHeader>(reader, cancellationToken);
        EnsureUsable(header, modules);
        var stagedModules = modules
            ?? [.. _moduleData.Select(data => data.Module).Where(module => header.Modules.Contains(module.Name))];

        var rowCounts = new List<long>();
        foreach (var data in _moduleData.Where(data => header.Modules.Contains(data.Module.Name)))
        {
            foreach (var entityType in data.EntityTypesInFile.Select(EntityTypeOf))
            {
                var table = await ReadTableHeaderAsync(reader, data.Module, entityType, cancellationToken);
                rowCounts.Add(stagedModules.Contains(data.Module)
                    ? await StageTableAsync(reader, data.Module, entityType, table.Columns, cancellationToken)
                    : await SkipRowsAsync(reader, cancellationToken));
            }
        }

        var footer = await ReadJsonAsync<BackupFooter>(reader, cancellationToken);
        if (!footer.RowCounts.SequenceEqual(rowCounts) || await reader.ReadLineAsync(cancellationToken) is not null)
        {
            throw new InvalidDataException("Số dòng trong file không khớp dòng cuối file.");
        }

        return new StagedBackup(header.ShopName, header.CreatedAt, stagedModules);
    }

    public async Task<ImportedModule> ImportIntoEmptyModuleAsync(BackupModule backupModule, CancellationToken cancellationToken)
    {
        var data = DataOf(backupModule);

        // Khoá rồi mới kiểm tra: máy khác ghi vào sau lúc kiểm tra thì phải chờ nạp xong
        await LockAsync(data, cancellationToken);
        await EnsureEmptyAsync(data, cancellationToken);
        await EnsureSameShopAsync(backupModule, cancellationToken);
        if (await ListMismatchedUsernamesAsync(backupModule, cancellationToken) is { Count: > 0 } mismatched)
        {
            throw BackupImportErrors.AccountsMismatch(mismatched);
        }

        return await ImportAsync(data, cancellationToken);
    }

    public async Task<ImportedModule> ImportNewerModuleAsync(
        BackupModule backupModule, StagedBackup backup, CancellationToken cancellationToken)
    {
        var data = DataOf(backupModule);
        await LockAsync(data, cancellationToken);

        // So lại sau khi khoá: từ lúc kiểm tra file tới giờ có thể đã có đơn mới (mục 4.11 bước 4)
        var comparison = await CompareAsync(backupModule, backup, cancellationToken);
        return comparison.Outcome switch
        {
            BackupOutcome.FileNewer => await ImportAsync(data, cancellationToken),
            BackupOutcome.Unusable => throw BackupImportErrors.AccountsMismatch(comparison.MismatchedUsernames),
            _ => throw BackupImportErrors.NotNewer(backupModule.Name),
        };
    }

    /// <summary>Đưa phần này lên đúng như file. Người gọi đã khoá và đã chắc hệ thống không có phần nào mà file không có.</summary>
    private async Task<ImportedModule> ImportAsync(BackupModuleData data, CancellationToken cancellationToken)
    {
        var module = data.Module;
        await EndSessionsAsync(data, cancellationToken);

        var updatedRows = 0L;
        var addedRows = 0L;
        foreach (var table in new[] { EntityTypeOf(typeof(ShopSettings)), EntityTypeOf(typeof(User)) })
        {
            await ContinueIdsAsync(module, table, cancellationToken);
            updatedRows += await UpdateOlderAsync(module, table, cancellationToken);
            addedRows += await AddMissingAsync(module, table, cancellationToken);
        }

        var recordTables = InDependencyOrder(RecordTypesOf(data).Select(EntityTypeOf));
        foreach (var table in recordTables)
        {
            addedRows += await CountAsync(CountPendingSql(module, table, "existing.id IS NULL"), cancellationToken);
            updatedRows += await CountAsync(CountPendingSql(module, table, "existing.id IS NOT NULL"), cancellationToken);
            await ContinueIdsAsync(module, table, cancellationToken);
        }

        await MakeSameAsFileAsync(data, recordTables, cancellationToken);
        foreach (var table in recordTables)
        {
            await EnsureSameAsFileAsync(module, table, cancellationToken);
        }

        if (data.OwnAuditLogType is { } ownAuditLogType)
        {
            addedRows += await AddAuditLogsAsync(module, EntityTypeOf(ownAuditLogType), cancellationToken);
        }

        addedRows += await AddAuditLogsAsync(module, EntityTypeOf(typeof(AuditLog)), cancellationToken);
        await MergeCountersAsync(module, cancellationToken);
        return new ImportedModule(module.Name, addedRows, updatedRows);
    }

    private void EnsureUsable(BackupHeader header, IReadOnlyList<BackupModule>? modules)
    {
        if (header.Format != BackupFileFormat.Name)
        {
            throw new InvalidDataException("Không phải bản sao lưu của app.");
        }

        if (header.Version != BackupFileFormat.Version || header.SchemaVersion != dbContext.Database.GetMigrations().Last())
        {
            throw BackupImportErrors.SchemaMismatch(header.AppVersion);
        }

        if (modules is not null && modules.Any(module => !header.Modules.Contains(module.Name)))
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

    // File hỏng giữa chừng có thể vẫn giải mã ra chữ; khi đó PostgreSQL là nơi thấy giá trị sai kiểu (lỗi nhóm 22) hoặc mã số trùng
    private async Task<long> StageTableAsync(
        StreamReader reader, BackupModule module, IEntityType entityType, IReadOnlyList<string> columns, CancellationToken cancellationToken)
    {
        try
        {
            return await CopyTableAsync(reader, module, entityType, columns, cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState.StartsWith("22", StringComparison.Ordinal)
            || exception.SqlState is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.NotNullViolation)
        {
            throw new InvalidDataException("Dữ liệu trong file sai kiểu.", exception);
        }
    }

    private async Task<long> CopyTableAsync(
        StreamReader reader, BackupModule module, IEntityType entityType, IReadOnlyList<string> columns, CancellationToken cancellationToken)
    {
        var staged = StagedName(module, entityType);
        await ExecuteAsync(
            $"CREATE TEMP TABLE {staged} (LIKE {DatabaseTables.QualifiedName(entityType)}) ON COMMIT DROP", cancellationToken);

        var connection = (NpgsqlConnection)dbContext.Database.GetDbConnection();
        var copy = await connection.BeginTextImportAsync($"COPY {staged} ({Quoted(columns)}) FROM STDIN", cancellationToken);
        long rowCount = 0;
        while (await ReadRowAsync(reader, cancellationToken) is { } row)
        {
            await copy.WriteAsync(row.AsMemory(), cancellationToken);
            await copy.WriteAsync("\n".AsMemory(), cancellationToken);
            rowCount++;
        }

        // Báo hết COPY trước khi chạy câu lệnh khác trên cùng kết nối
        await copy.DisposeAsync();
        await ExecuteAsync($"CREATE UNIQUE INDEX ON {staged} (id)", cancellationToken);
        await ExecuteAsync($"ANALYZE {staged}", cancellationToken);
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

    private async Task LockAsync(BackupModuleData data, CancellationToken cancellationToken)
    {
        // App không có quyền khoá bảng chỉ thêm; thêm dòng ở đó luôn phải ghi kèm một bảng bị khoá ở đây
        // Nạp nhà trọ thì không khoá phiên và bộ đếm: việc bán hàng không được gián đoạn (mục 4.11 bước 5)
        Type[] sharedTypes = HasDevices(data)
            ? [typeof(Counter), typeof(ShopSettings), typeof(User), typeof(UserSession)]
            : [typeof(ShopSettings), typeof(User)];
        var tables = sharedTypes.Concat(data.EntityTypes)
            .Select(EntityTypeOf)
            .Select(DatabaseTables.QualifiedName)
            .Except(AppendOnlyTables.In(dbContext.Model));
        await ExecuteAsync($"LOCK TABLE {string.Join(", ", tables)} IN SHARE ROW EXCLUSIVE MODE", cancellationToken);
    }

    private async Task EnsureEmptyAsync(BackupModuleData data, CancellationToken cancellationToken)
    {
        // Đăng nhập xem phần nạp trước là đã có thiết bị, nên thiết bị không tính (mục 4.11, quy tắc 5)
        foreach (var table in data.EntityTypes.Where(type => type != typeof(Device)).Select(EntityTypeOf))
        {
            if (await CountAsync($"SELECT count(*) AS \"Value\" FROM {DatabaseTables.QualifiedName(table)}", cancellationToken) > 0)
            {
                throw BackupImportErrors.ModuleNotEmpty(data.Module.Name);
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
    private Task<List<string>> ListMismatchedUsernamesAsync(BackupModule module, CancellationToken cancellationToken)
    {
        var users = EntityTypeOf(typeof(User));
        var superAdmin = EnumDatabaseValues.From(UserRole.SuperAdmin);
        return ListAsync(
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
    }

    // Mục 4.11, quy tắc 5. Phần có danh sách thiết bị thì lấy thiết bị theo file, nên mọi phiên phải hết
    private async Task EndSessionsAsync(BackupModuleData data, CancellationToken cancellationToken)
    {
        if (HasDevices(data))
        {
            await dbContext.Set<UserSession>().ExecuteDeleteAsync(cancellationToken);

            // Máy chưa có trong file tự đăng ký lại lúc đăng nhập. Đơn đang có đều có trong file nên không trỏ tới các máy này
            var devices = EntityTypeOf(typeof(Device));
            await ExecuteAsync(
                $"""
                DELETE FROM {DatabaseTables.QualifiedName(devices)} AS existing WHERE NOT EXISTS (
                    SELECT 1 FROM {StagedName(data.Module, devices)} AS staged
                    WHERE staged.id = existing.id AND staged.created_at = existing.created_at)
                """,
                cancellationToken);
            return;
        }

        var users = EntityTypeOf(typeof(User));
        await ExecuteAsync(
            $"""
            UPDATE {DatabaseTables.QualifiedName(EntityTypeOf(typeof(UserSession)))} SET ended_at = now(), updated_at = now()
            WHERE ended_at IS NULL AND user_id IN (
                SELECT existing.id FROM {DatabaseTables.QualifiedName(users)} AS existing
                JOIN {StagedName(data.Module, users)} AS staged ON staged.id = existing.id AND {AccountChanged})
            """,
            cancellationToken);
    }

    // Mục 4.11, quy tắc 6: đã có thì giữ bản có giờ sửa mới hơn
    private Task<int> UpdateOlderAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken) =>
        ExecuteAsync(
            $"""
            UPDATE {DatabaseTables.QualifiedName(table)} AS existing SET {SetFromStaged(ColumnsOf(table))}
            FROM {StagedName(module, table)} AS staged
            WHERE staged.id = existing.id AND staged.updated_at > existing.updated_at
            """,
            cancellationToken);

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
    private async Task<long> AddAuditLogsAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken)
    {
        await ContinueIdsAsync(module, table, cancellationToken);
        var addedRows = await AddMissingAsync(module, table, cancellationToken);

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

    // Làm trước khi thêm dòng của file, để máy khác đang ghi (nhật ký của phần kia) không nhận trùng số. Chỉ tăng, không giảm
    private Task<int> ContinueIdsAsync(BackupModule module, IEntityType table, CancellationToken cancellationToken) =>
        ExecuteAsync(
            $"""
            SELECT setval(numbering.sequence_name, numbering.last_id)
            FROM (SELECT pg_get_serial_sequence('{DatabaseTables.QualifiedName(table)}', '{IdColumn}')::regclass AS sequence_name,
                         (SELECT max(id) FROM {StagedName(module, table)}) AS last_id) AS numbering
            WHERE numbering.last_id > coalesce(pg_sequence_last_value(numbering.sequence_name), 0)
            """,
            cancellationToken);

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

    private BackupModuleData DataOf(BackupModule backupModule) => _moduleData.Single(data => data.Module == backupModule);

    private static bool HasDevices(BackupModuleData data) => data.EntityTypes.Contains(typeof(Device));

    /// <summary>Bảng phải giống hệt file sau khi nạp. Nhật ký thì giữ cả hai bên nên không tính.</summary>
    private static IEnumerable<Type> RecordTypesOf(BackupModuleData data) => data.EntityTypes.Where(type => type != data.OwnAuditLogType);

    private IEntityType EntityTypeOf(Type type) =>
        dbContext.Model.FindEntityType(type) ?? throw new InvalidOperationException($"{type.Name} chưa có trong AppDbContext.");

    private static string StagedName(BackupModule module, IEntityType entityType) =>
        $"\"staged_{module.Name}_{DatabaseTables.QualifiedName(entityType).Replace("\"", string.Empty, StringComparison.Ordinal)}\"";

    private static IEnumerable<string> ColumnsOf(IEntityType entityType) =>
        entityType.GetProperties().Select(property => property.GetColumnName());

    private static string Quoted(IEnumerable<string> columns) => string.Join(", ", columns.Select(column => $"\"{column}\""));
}
