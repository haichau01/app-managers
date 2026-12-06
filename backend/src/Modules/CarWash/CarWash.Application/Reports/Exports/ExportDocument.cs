namespace CarWash.Application.Reports.Exports;

/// <summary>Kiểu một cột, để Excel lưu dạng số, dạng ngày và bản in định dạng đúng (mục 10.1).</summary>
public static class ExportColumnTypes
{
    public const string Text = "TEXT";

    /// <summary>Tiền, số nguyên đồng (<see cref="long"/>).</summary>
    public const string Money = "MONEY";

    /// <summary>Số lượng hoặc giá vốn có phần lẻ (<see cref="decimal"/>).</summary>
    public const string Number = "NUMBER";

    /// <summary>Thời điểm (<see cref="DateTimeOffset"/>), ghi theo giờ Việt Nam.</summary>
    public const string DateTime = "DATE_TIME";
}

public sealed record ExportColumn(string Header, string Type);

/// <summary>
/// Một bảng. Mỗi ô là chuỗi, <see cref="long"/>, <see cref="decimal"/>, <see cref="DateTimeOffset"/> theo kiểu cột, hoặc trống.
/// <see cref="TotalRow"/> nằm ngay dưới tiêu đề cột (mục 10.1); trống nếu bảng không có dòng tổng.
/// <see cref="Notes"/> ghi ngay dưới bảng.
/// </summary>
public sealed record ExportTable(
    IReadOnlyList<ExportColumn> Columns,
    IReadOnlyList<object?>? TotalRow,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    IReadOnlyList<string> Notes);

/// <summary>Một sheet của file Excel, cũng là một phần của bản in (mục 10.2).</summary>
public sealed record ExportSection(string Name, IReadOnlyList<ExportTable> Tables);

/// <summary>
/// Một báo cáo để xuất, dùng chung cho file Excel và bản in, nên hai bản luôn cùng số liệu (NT07, F33).
/// <see cref="HeaderLines"/>: thời gian, bộ lọc, "Lập lúc ..., người lập: ..." (mục 10.1).
/// <see cref="FileName"/> không có đuôi; bản in dùng làm tên gợi ý khi lưu PDF.
/// <see cref="IsLandscape"/>: quỹ chi tiết in A4 ngang, còn lại A4 dọc.
/// </summary>
public sealed record ExportDocument(
    string FileName,
    string? ShopName,
    string Title,
    IReadOnlyList<string> HeaderLines,
    bool IsLandscape,
    IReadOnlyList<ExportSection> Sections);
