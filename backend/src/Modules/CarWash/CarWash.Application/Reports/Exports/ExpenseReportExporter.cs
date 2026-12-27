using System.Globalization;

namespace CarWash.Application.Reports.Exports;

/// <summary>Xuất báo cáo khoản chi (F53, mục 10.7): bảng tổng theo loại và bảng từng phiếu, cùng số liệu với M27.</summary>
public sealed class ExpenseReportExporter(ExpenseReportService reportService, ExportStamps stamps)
{
    private const string ScopeNote = "Không gồm chuyển quỹ, hoàn tiền khách, phiếu đã huỷ và phiếu nhập không trả tiền từ quỹ.";

    private static readonly ExportColumn[] SummaryColumns =
    [
        new("Loại chi", ExportColumnTypes.Text),
        new("Số phiếu", ExportColumnTypes.Number),
        new("Số tiền", ExportColumnTypes.Money),
    ];

    private static readonly ExportColumn[] EntryColumns =
    [
        new("Thời gian", ExportColumnTypes.DateTime),
        new("Mã phiếu", ExportColumnTypes.Text),
        new("Loại chi", ExportColumnTypes.Text),
        new("Nội dung", ExportColumnTypes.Text),
        new("Quỹ", ExportColumnTypes.Text),
        new("Số tiền", ExportColumnTypes.Money),
        new("Người tạo", ExportColumnTypes.Text),
    ];

    public async Task<ExportDocument> CreateAsync(DateOnly from, DateOnly to, string createdByName, CancellationToken cancellationToken)
    {
        var stamp = await stamps.CreateAsync(createdByName, cancellationToken);
        var report = await reportService.GetAsync(from, to, cancellationToken);

        var summary = new ExportTable(
            SummaryColumns,
            [string.Create(CultureInfo.InvariantCulture, $"Số loại: {report.Rows.Count}"), null, report.TotalAmount],
            [.. report.Rows.Select(row => (IReadOnlyList<object?>)[row.Name, (decimal)row.Entries.Count, row.Amount])],
            [ScopeNote]);
        var entries = new ExportTable(
            EntryColumns,
            ["Tổng chi", null, null, null, null, report.TotalAmount, null],
            [
                .. report.Rows.SelectMany(row => row.Entries.Select(entry => (IReadOnlyList<object?>)
                    [entry.OccurredAt, entry.Code, row.Name, entry.Description, entry.FundName, entry.Amount, entry.CreatedByName])),
            ],
            Notes: []);
        return new ExportDocument(
            $"KhoanChi_{ExportStamp.FileDate(report.From)}_{ExportStamp.FileDate(report.To)}",
            stamp.ShopName,
            "Báo cáo khoản chi",
            [ExportStamp.PeriodLine(report.From, report.To), stamp.CreatedLine],
            IsLandscape: true,
            [new ExportSection("Theo loại", [summary]), new ExportSection("Chi tiết phiếu", [entries])]);
    }
}
