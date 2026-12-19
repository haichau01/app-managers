using System.Text.Json;

namespace AppManagers.Infrastructure.Backup;

/// <summary>
/// Dạng file trước khi mã hoá: gzip của các dòng chữ UTF-8.
/// Dòng đầu là <see cref="BackupHeader"/>; mỗi bảng là một dòng <see cref="BackupTableHeader"/>, các dòng dữ liệu dạng COPY
/// của PostgreSQL, rồi dòng "\."; dòng cuối là <see cref="BackupFooter"/>, thiếu dòng này là file bị cắt.
/// File chỉ có dữ liệu, không có câu lệnh, nên nạp file lạ cũng không chạy được lệnh nào (mục 11.3).
/// </summary>
internal static class BackupFileFormat
{
    public const string Name = "app-managers-backup";

    /// <summary>Đổi cách ghi file thì tăng số này.</summary>
    public const int Version = 1;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>COPY viết dấu "\" trong dữ liệu thành "\\", nên dòng này không trùng dữ liệu.</summary>
    public static ReadOnlyMemory<byte> EndOfTable { get; } = "\\.\n"u8.ToArray();

    public static ReadOnlyMemory<byte> EndOfLine { get; } = "\n"u8.ToArray();
}

/// <param name="SchemaVersion">Migration mới nhất: file chỉ nạp được vào đúng cấu trúc này (trường hợp 47).</param>
/// <param name="AppVersion">Thẻ image đã tạo file; "dev" khi không đặt App:Version.</param>
internal sealed record BackupHeader(
    string Format,
    int Version,
    DateTimeOffset CreatedAt,
    string ShopName,
    DateTimeOffset ShopCreatedAt,
    string SchemaVersion,
    string AppVersion,
    IReadOnlyList<string> Modules);

internal sealed record BackupTableHeader(string Module, string Table, IReadOnlyList<string> Columns);

/// <param name="RowCounts">Số dòng từng bảng, theo thứ tự trong file.</param>
internal sealed record BackupFooter(IReadOnlyList<long> RowCounts);
