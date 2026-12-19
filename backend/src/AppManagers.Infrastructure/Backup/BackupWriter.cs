using System.Data;
using System.IO.Compression;
using System.Text.Json;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Persistence.Records;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Backup;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;
using AppManagers.Shared.Settings.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AppManagers.Infrastructure.Backup;

/// <summary>Xuất từng bảng bằng COPY, đọc thẳng từ PostgreSQL ra file nên không giữ dữ liệu trong bộ nhớ (mục 16.5).</summary>
internal sealed class BackupWriter(
    AppDbContext dbContext,
    IEnumerable<BackupModuleData> moduleData,
    IConfiguration configuration,
    TimeProvider timeProvider) : IBackupWriter
{
    private const string UnknownAppVersion = "dev";
    private const int CopyBufferSize = 81_920;

    private readonly IReadOnlyList<BackupModuleData> _moduleData = [.. moduleData];

    public IReadOnlyList<BackupModule> Modules => [.. _moduleData.Select(data => data.Module)];

    public async Task WriteAsync(IReadOnlyList<BackupModule> modules, Stream destination, CancellationToken cancellationToken)
    {
        // Repeatable Read: mọi bảng đọc cùng một thời điểm dù máy khác đang bán. Chỉ đọc nên không chặn ai (mục 4.11)
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync("SET TRANSACTION READ ONLY", cancellationToken);

        // Ảnh CCCD ra chữ hex dài gấp đôi; mức Fastest gần như không thu lại được phần đó
        await using var gzip = new GZipStream(destination, CompressionLevel.Optimal, leaveOpen: true);
        await WriteLineAsync(gzip, await CreateHeaderAsync(modules, cancellationToken), cancellationToken);

        var rowCounts = new List<long>();
        foreach (var data in _moduleData.Where(data => modules.Contains(data.Module)))
        {
            foreach (var table in TablesOf(data))
            {
                rowCounts.Add(await WriteTableAsync(gzip, data.Module.Name, table, cancellationToken));
            }
        }

        await WriteLineAsync(gzip, new BackupFooter(rowCounts), cancellationToken);
    }

    private async Task<BackupHeader> CreateHeaderAsync(IReadOnlyList<BackupModule> modules, CancellationToken cancellationToken)
    {
        // Lấy giờ trước câu đọc đầu tiên, để giờ tạo file không muộn hơn dữ liệu trong file
        var createdAt = timeProvider.GetUtcNow();
        var shop = await dbContext.Set<ShopSettings>().AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            ?? throw TestDataReset.ShopNotInitialized();

        return new BackupHeader(
            BackupFileFormat.Name,
            BackupFileFormat.Version,
            createdAt,
            shop.Name,
            shop.CreatedAt,
            dbContext.Database.GetMigrations().Last(),
            configuration["App:Version"] is { Length: > 0 } appVersion ? appVersion : UnknownAppVersion,
            [.. modules.Select(module => module.Name)]);
    }

    private IReadOnlyList<BackupTable> TablesOf(BackupModuleData data)
    {
        var ownTables = data.EntityTypes.Select(type => new BackupTable(EntityTypeOf(type), Filter: null)).ToList();
        var auditLogs = new BackupTable(EntityTypeOf(typeof(AuditLog)), AuditLogFilter(data.SharedAuditLogs));
        var counterIds = IdsSql(dbContext.Set<Counter>().Where(data.OwnsCounter).Select(counter => counter.Id));

        return
        [
            new BackupTable(EntityTypeOf(typeof(ShopSettings)), Filter: null),
            new BackupTable(EntityTypeOf(typeof(User)), UserFilter(data, [.. ownTables, auditLogs])),
            new BackupTable(EntityTypeOf(typeof(Counter)), $"IN ({counterIds})"),
            auditLogs,
            .. ownTables,
        ];
    }

    private string AuditLogFilter(SharedAuditLogPart part)
    {
        var shownToOwner = IdsSql(ShopAuditLogs.Of(dbContext).Select(log => log.Id));
        return part == SharedAuditLogPart.ShownToShopOwner ? $"IN ({shownToOwner})" : $"NOT IN ({shownToOwner})";
    }

    // Tài khoản của phần này và mọi người có tên trong dữ liệu, để file tự nạp được mà không thiếu khoá ngoại (mục 4.11)
    private string UserFilter(BackupModuleData data, IReadOnlyList<BackupTable> tables)
    {
        var userType = EntityTypeOf(typeof(User));
        var roles = string.Join(", ", data.AccountRoles.Select(role => $"'{EnumDatabaseValues.From(role)}'"));
        var accounts = $"SELECT \"id\" FROM {DatabaseTables.QualifiedName(userType)} WHERE \"{ColumnOf(userType, nameof(User.Role))}\" IN ({roles})";

        var mentions =
            from table in tables
            from foreignKey in table.EntityType.GetForeignKeys()
            where foreignKey.PrincipalEntityType == userType
            let column = $"\"{ColumnOf(table.EntityType, foreignKey.Properties.Single().Name)}\""
            select $"SELECT {column} FROM {DatabaseTables.QualifiedName(table.EntityType)}{table.WhereSql}";

        return $"IN ({string.Join(" UNION ", mentions.Prepend(accounts))})";
    }

    private async Task<long> WriteTableAsync(Stream output, string module, BackupTable table, CancellationToken cancellationToken)
    {
        var columns = table.EntityType.GetProperties().Select(property => ColumnOf(table.EntityType, property.Name)).ToList();
        var tableName = DatabaseTables.QualifiedName(table.EntityType);
        await WriteLineAsync(output, new BackupTableHeader(module, tableName, columns), cancellationToken);

        // Tên bảng, cột lấy từ model EF, không từ người dùng, nên ghép vào câu lệnh được
        var select = $"SELECT {string.Join(", ", columns.Select(column => $"\"{column}\""))} FROM {tableName}{table.WhereSql}";
        var connection = (NpgsqlConnection)dbContext.Database.GetDbConnection();
        long rowCount;
        using (var rows = await connection.BeginTextExportAsync($"COPY ({select}) TO STDOUT", cancellationToken))
        {
            rowCount = await CopyRowsAsync(rows, output, cancellationToken);
        }

        await output.WriteAsync(BackupFileFormat.EndOfTable, cancellationToken);
        return rowCount;
    }

    /// <returns>Số dòng. COPY viết dấu xuống dòng trong dữ liệu thành "\n" hai ký tự, nên mỗi dấu xuống dòng là một dòng dữ liệu.</returns>
    private static async Task<long> CopyRowsAsync(TextReader rows, Stream output, CancellationToken cancellationToken)
    {
        await using var writer = new StreamWriter(output, bufferSize: CopyBufferSize, leaveOpen: true);
        var buffer = new char[CopyBufferSize];
        long rowCount = 0;
        int read;
        while ((read = await rows.ReadAsync(buffer, cancellationToken)) > 0)
        {
            rowCount += buffer.AsSpan(0, read).Count('\n');
            await writer.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return rowCount;
    }

    private static async Task WriteLineAsync<TLine>(Stream output, TLine line, CancellationToken cancellationToken)
    {
        await JsonSerializer.SerializeAsync(output, line, BackupFileFormat.Json, cancellationToken);
        await output.WriteAsync(BackupFileFormat.EndOfLine, cancellationToken);
    }

    private IEntityType EntityTypeOf(Type type) =>
        dbContext.Model.FindEntityType(type) ?? throw new InvalidOperationException($"{type.Name} chưa có trong AppDbContext.");

    private static string ColumnOf(IEntityType entityType, string propertyName) => entityType.GetProperty(propertyName).GetColumnName();

    // COPY không nhận tham số. Truy vấn có biến thì EF in "-- @tên=..." ở đầu: báo lỗi ngay thay vì ra câu lệnh sai
    private static string IdsSql(IQueryable<long> ids)
    {
        var sql = ids.ToQueryString();
        return sql.StartsWith("--", StringComparison.Ordinal)
            ? throw new InvalidOperationException("Bộ lọc của bản sao lưu chỉ được so với giá trị cố định.")
            : sql;
    }

    /// <param name="Filter">Điều kiện trên cột id, ví dụ "IN (...)"; null là lấy cả bảng.</param>
    private sealed record BackupTable(IEntityType EntityType, string? Filter)
    {
        public string WhereSql => Filter is null ? string.Empty : $" WHERE \"id\" {Filter}";
    }
}
