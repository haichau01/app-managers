using System.Globalization;
using System.Text.Json;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Backup;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AppManagers.Infrastructure.Backup;

/// <summary>So file với dữ liệu đang có theo mã số, giờ tạo, giờ sửa và mã chống trùng (mục 4.11, "Quy tắc so").</summary>
internal sealed partial class BackupImporter
{
    private const string OtherGroup = "other";
    private const int MaxCodesPerGroup = 100;

    // Đăng nhập cũng đổi giờ sửa của tài khoản, nên chỉ coi là đổi khi thông tin người dùng hoặc mật khẩu khác
    private const string AccountChanged = """
        staged.updated_at > existing.updated_at
        AND (staged.last_name, staged.first_name, staged.password_hash, staged.role, staged.status, staged.deleted_at)
            IS DISTINCT FROM (existing.last_name, existing.first_name, existing.password_hash, existing.role, existing.status, existing.deleted_at)
        """;

    // Việc đang ghi dở lúc tải file có giờ tạo trước giờ file mà không có trong file. Sát giờ file thì không coi là đã xoá
    private static readonly TimeSpan UnfinishedWriteMargin = TimeSpan.FromMinutes(1);

    // Mã người dùng thấy, theo thứ tự ưu tiên: đơn đã thu tiền hiện mã hoá đơn
    private static readonly string[] CodeColumns = ["invoice_code", "order_code", "temporary_code", "code"];
    private static readonly string[] IdempotencyColumns = ["idempotency_key", "client_order_id"];

    public async Task<ModuleComparison> CompareAsync(BackupModule backupModule, StagedBackup backup, CancellationToken cancellationToken)
    {
        await EnsureSameShopAsync(backupModule, cancellationToken);
        var mismatched = await ListMismatchedUsernamesAsync(backupModule, cancellationToken);
        if (mismatched.Count > 0)
        {
            return ModuleComparison.Unusable(backupModule.Name, BackupImportErrors.AccountsMismatchCode, mismatched);
        }

        var data = DataOf(backupModule);
        var comparedTypes = RecordTypesOf(data).Where(type => type != typeof(Device)).ToList();
        var systemDataUntil = await FindLastChangeAsync(data, comparedTypes, cancellationToken);

        var tables = new Dictionary<Type, TableComparison>();
        foreach (var type in comparedTypes)
        {
            tables[type] = await CompareTableAsync(data, EntityTypeOf(type), backup.CreatedAt, systemDataUntil, cancellationToken);
        }

        var users = EntityTypeOf(typeof(User));
        var (staged, existing) = (StagedName(backupModule, users), DatabaseTables.QualifiedName(users));
        return new ModuleComparison(
            backupModule.Name,
            OutcomeOf(tables.Values),
            UnusableReason: null,
            systemDataUntil,
            GroupsOf(data, tables),
            await ListAsync(
                $"""
                SELECT concat_ws(' ', staged.last_name, staged.first_name) AS "Value" FROM {staged} AS staged
                WHERE NOT EXISTS (SELECT 1 FROM {existing} AS existing WHERE existing.id = staged.id) ORDER BY staged.id
                """,
                cancellationToken),
            await ListAsync(
                $"""
                SELECT concat_ws(' ', staged.last_name, staged.first_name) AS "Value" FROM {staged} AS staged
                JOIN {existing} AS existing ON existing.id = staged.id AND {AccountChanged} ORDER BY staged.id
                """,
                cancellationToken),
            MismatchedUsernames: []);
    }

    private static BackupOutcome OutcomeOf(IReadOnlyCollection<TableComparison> tables)
    {
        if (tables.All(table => table.OnlyInFile == 0))
        {
            return BackupOutcome.UpToDate;
        }

        return tables.All(table => table.OnlyInSystem == 0) ? BackupOutcome.FileNewer : BackupOutcome.Diverged;
    }

    private static List<RecordGroupComparison> GroupsOf(BackupModuleData data, Dictionary<Type, TableComparison> tables)
    {
        var groupedTypes = data.RecordGroups.SelectMany(group => group.EntityTypes).ToHashSet();
        var other = new BackupRecordGroup(OtherGroup, [.. tables.Keys.Where(type => !groupedTypes.Contains(type))]);
        return [.. data.RecordGroups.Append(other).Select(group =>
        {
            var members = group.EntityTypes.Select(type => tables[type]).ToList();
            return new RecordGroupComparison(
                group.Name,
                members.Sum(table => table.Added),
                members.Sum(table => table.Updated),
                members.Sum(table => table.OnlyInSystem),
                members.Sum(table => table.OnlyInFile),
                [.. members.SelectMany(table => table.SystemCodes).Take(MaxCodesPerGroup)],
                [.. members.SelectMany(table => table.FileCodes).Take(MaxCodesPerGroup)]);
        })];
    }

    /// <summary>
    /// Lần ghi gần nhất của phần này trên hệ thống. Gồm cả nhật ký của các bảng này, vì xoá một danh mục chỉ để lại dấu ở
    /// nhật ký. Không gồm đăng nhập, tải file: nếu tính thì mở app để nạp cũng thành rẽ nhánh (quy tắc 5).
    /// </summary>
    private Task<DateTimeOffset?> FindLastChangeAsync(
        BackupModuleData data, IReadOnlyList<Type> comparedTypes, CancellationToken cancellationToken)
    {
        var changes = comparedTypes.Select(EntityTypeOf).Select(table =>
            $"SELECT max({(HasUpdatedAt(table) ? "greatest(created_at, updated_at)" : "created_at")}) AS changed_at FROM {DatabaseTables.QualifiedName(table)}");
        var logs = data.OwnAuditLogType is { } ownAuditLogType
            ? $"SELECT max(created_at) FROM {DatabaseTables.QualifiedName(EntityTypeOf(ownAuditLogType))}"
            : $"""
               SELECT max(created_at) FROM {DatabaseTables.QualifiedName(EntityTypeOf(typeof(AuditLog)))}
               WHERE entity_type IN ({string.Join(", ", comparedTypes.Select(type => $"'{BareTableName(EntityTypeOf(type))}'"))})
               """;
        var sql = $"SELECT max(changed_at) AS \"Value\" FROM ({string.Join(" UNION ALL ", changes.Append(logs))}) AS changes";
        return dbContext.Database.SqlQueryRaw<DateTimeOffset?>(sql).SingleAsync(cancellationToken);
    }

    /// <summary>
    /// Mỗi dòng thuộc đúng một trạng thái. Dòng chỉ một bên có, ở bảng xoá được: bên kia đã xoá nếu bên kia còn ghi
    /// việc khác sau khi dòng này có; nếu không thì bên kia chưa từng có. Dòng thuộc bản ghi gốc mà nhật ký bên kia ghi đã xoá thì
    /// luôn là đã xoá, ở mọi bảng.
    /// </summary>
    private async Task<TableComparison> CompareTableAsync(
        BackupModuleData data,
        IEntityType table,
        DateTimeOffset fileCreatedAt,
        DateTimeOffset? systemDataUntil,
        CancellationToken cancellationToken)
    {
        var isDeletable = data.DeletableTypes.Contains(table.ClrType);
        var hasUpdatedAt = HasUpdatedAt(table);
        var deletedOnSystem = isDeletable && systemDataUntil is { } until
            ? $"staged.created_at <= {Literal(until - UnfinishedWriteMargin)}"
            : "false";
        var deletedInFile = isDeletable
            ? $"{(hasUpdatedAt ? "greatest(existing.created_at, existing.updated_at)" : "existing.created_at")} <= {Literal(fileCreatedAt - UnfinishedWriteMargin)}"
            : "false";
        var purgedRows = EntityTypeOf(data.PurgedRowType);
        deletedOnSystem += $" OR {IsPurged(table, "staged", DatabaseTables.QualifiedName(purgedRows))}";
        deletedInFile += $" OR {IsPurged(table, "existing", StagedName(data.Module, purgedRows))}";
        if (table != purgedRows && data.DeletableOwner is { } owner && data.OwnAuditLogType is { } logType)
        {
            string OnSystem(IEntityType entityType) => DatabaseTables.QualifiedName(entityType);
            string InBackup(IEntityType entityType) => StagedName(data.Module, entityType);
            var logs = EntityTypeOf(logType);
            deletedOnSystem += $" OR {IsDeletedWithOwner(data, owner, table, "staged", InBackup, OnSystem(logs))}";
            deletedInFile += $" OR {IsDeletedWithOwner(data, owner, table, "existing", OnSystem, InBackup(logs))}";
        }

        var isOtherRecord = string.Join(
            " OR ",
            ColumnsOf(table).Where(column => IdempotencyColumns.Contains(column))
                .Select(column => $"staged.{column} IS DISTINCT FROM existing.{column}")
                .Prepend("staged.created_at <> existing.created_at"));
        var byUpdatedAt = hasUpdatedAt
            ? "WHEN staged.updated_at > existing.updated_at THEN 'UPDATED' WHEN staged.updated_at < existing.updated_at THEN 'SYSTEM'"
            : string.Empty;

        const string InSystem = "state IN ('SYSTEM', 'BOTH')";
        const string InFile = "state IN ('ADDED', 'UPDATED', 'REMOVED', 'BOTH')";
        var json = await ListAsync(
            $"""
            WITH compared AS (
                SELECT {CodeOf(table, "staged")} AS file_code, {CodeOf(table, "existing")} AS system_code,
                    CASE
                        WHEN existing.id IS NULL THEN CASE WHEN {deletedOnSystem} THEN 'SYSTEM' ELSE 'ADDED' END
                        WHEN staged.id IS NULL THEN CASE WHEN {deletedInFile} THEN 'REMOVED' ELSE 'SYSTEM' END
                        WHEN {isOtherRecord} THEN 'BOTH'
                        {byUpdatedAt}
                        ELSE 'SAME'
                    END AS state
                FROM {StagedName(data.Module, table)} AS staged
                FULL JOIN {DatabaseTables.QualifiedName(table)} AS existing ON existing.id = staged.id)
            SELECT json_build_object(
                'added', count(*) FILTER (WHERE state = 'ADDED'),
                'updated', count(*) FILTER (WHERE state = 'UPDATED'),
                'onlyInSystem', count(*) FILTER (WHERE {InSystem}),
                'onlyInFile', count(*) FILTER (WHERE {InFile}),
                'systemCodes', {CodesSql("system_code", InSystem)},
                'fileCodes', {CodesSql("file_code", InFile)})::text AS "Value"
            FROM compared
            """,
            cancellationToken);
        return JsonSerializer.Deserialize<TableComparison>(json.Single(), BackupFileFormat.Json)
            ?? throw new InvalidOperationException("PostgreSQL không trả kết quả so.");
    }

    /// <param name="otherSidePurgedRows">Bảng dòng đã xoá hẳn ở bên không có dòng này.</param>
    private static string IsPurged(IEntityType table, string row, string otherSidePurgedRows) =>
        $"""
        EXISTS (
            SELECT 1 FROM {otherSidePurgedRows} AS purged
            WHERE purged.table_name = '{BareTableName(table)}' AND purged.row_id = {row}.id AND purged.row_created_at = {row}.created_at)
        """;

    /// <param name="tableName">Tên bảng ở bên đang có dòng này.</param>
    /// <param name="otherSideLogs">Nhật ký ở bên không có dòng này.</param>
    private string IsDeletedWithOwner(
        BackupModuleData data,
        BackupDeletableOwner owner,
        IEntityType table,
        string row,
        Func<IEntityType, string> tableName,
        string otherSideLogs)
    {
        var ownerTable = EntityTypeOf(owner.OwnerType);
        var changedAt = HasUpdatedAt(table) ? $"greatest({row}.created_at, {row}.updated_at)" : $"{row}.created_at";
        return $"""
            EXISTS (
                SELECT 1 FROM {otherSideLogs} AS logs
                WHERE logs.action = '{owner.DeleteAction}' AND logs.entity_type = '{BareTableName(ownerTable)}'
                    AND logs.entity_id = {OwnerIdOf(data, ownerTable, table, row, tableName)} AND logs.created_at >= {changedAt})
            """;
    }

    // Đi theo khoá ngoại bắt buộc tới bản ghi gốc: dòng hoá đơn, hoá đơn, hợp đồng, phòng rồi tới nhà trọ
    private static string OwnerIdOf(
        BackupModuleData data, IEntityType ownerTable, IEntityType table, string row, Func<IEntityType, string> tableName)
    {
        if (table == ownerTable)
        {
            return $"{row}.id";
        }

        var parentKey = table.GetForeignKeys().First(foreignKey =>
            foreignKey.IsRequired && foreignKey.PrincipalEntityType != table && data.EntityTypes.Contains(foreignKey.PrincipalEntityType.ClrType));
        var parent = parentKey.PrincipalEntityType;
        var parentRow = $"{row}_parent";
        var ownerId = OwnerIdOf(data, ownerTable, parent, parentRow, tableName);
        return $"(SELECT {ownerId} FROM {tableName(parent)} AS {parentRow} WHERE {parentRow}.id = {row}.{parentKey.Properties[0].GetColumnName()})";
    }

    private static string CodeOf(IEntityType table, string alias)
    {
        var columns = CodeColumns.Intersect(ColumnsOf(table)).Select(column => $"{alias}.{column}").ToList();
        return columns.Count == 0 ? "NULL::text" : $"coalesce({string.Join(", ", columns)})";
    }

    // Phiếu chuyển quỹ có hai dòng cùng mã
    private static string CodesSql(string column, string condition) =>
        $"""
        (SELECT coalesce(json_agg(code), '[]'::json) FROM (
            SELECT DISTINCT {column} AS code FROM compared WHERE {condition} AND {column} IS NOT NULL ORDER BY 1 LIMIT {MaxCodesPerGroup}) AS codes)
        """;

    private static string BareTableName(IEntityType table) => DatabaseTables.QualifiedName(table).Split('.')[1].Trim('"');

    private static string Literal(DateTimeOffset instant) =>
        $"'{instant.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture)}+00'::timestamptz";

    private sealed record TableComparison(
        long Added,
        long Updated,
        long OnlyInSystem,
        long OnlyInFile,
        IReadOnlyList<string> SystemCodes,
        IReadOnlyList<string> FileCodes);
}
