using System.Globalization;
using AppManagers.Shared.Common;
using ClosedXML.Excel;
using Rental.Application.Reports;

namespace Rental.Api.Reports;

/// <summary>
/// File Excel của báo cáo tháng (PF23): mỗi khu một cột, cùng số với màn PM13. Nhiều khu thì thêm cột Tổng (PNT07).
/// Tiền lưu dạng số để tính tiếp được.
/// </summary>
internal static class RentalReportWorkbook
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private const string MoneyFormat = "#,##0";

    private static readonly (string Label, Func<PropertyReport, long> Pick, bool IsTotal)[] Lines =
    [
        ("Tiền phòng", report => report.Revenue.Rent, false),
        ("Điện", report => report.Revenue.Electricity, false),
        ("Nước", report => report.Revenue.Water, false),
        ("Dịch vụ", report => report.Revenue.Service, false),
        ("Khác (bồi thường, bớt)", report => report.Revenue.Other, false),
        ("Doanh thu", report => report.Revenue.Total, true),
        ("Chi phí (phiếu chi)", report => report.ExpenseAmount, false),
        ("Lợi nhuận", report => report.Profit, true),
        ("Đã thu trong tháng", report => report.ReceivedAmount, false),
        ("Còn nợ của hoá đơn tháng", report => report.DebtAmount, false),
        ("Cọc đang giữ lúc lập", report => report.DepositHeld, false),
    ];

    /// <param name="period">Tháng, dạng 2026-12.</param>
    public static byte[] Write(string period, IReadOnlyList<PropertyReport> reports, string createdByName, DateTimeOffset createdAt)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Báo cáo");
        sheet.Cell(1, 1).SetValue("Báo cáo nhà trọ").Style.Font.SetBold();
        sheet.Cell(2, 1).SetValue($"Tháng {period[5..]}/{period[..4]}. Doanh thu theo tháng của hoá đơn, đã thu theo ngày thu tiền");
        sheet.Cell(3, 1).SetValue(string.Create(
            CultureInfo.InvariantCulture, $"Lập lúc {VietnamClock.LocalTimeOf(createdAt):dd/MM/yyyy HH:mm}, người lập: {createdByName}"));

        const int HeaderRow = 5;
        sheet.Cell(HeaderRow, 1).SetValue("Khoản");
        var totalColumn = reports.Count + 2;
        for (var index = 0; index < reports.Count; index++)
        {
            sheet.Cell(HeaderRow, index + 2).SetValue(reports[index].PropertyName);
        }

        if (reports.Count > 1)
        {
            sheet.Cell(HeaderRow, totalColumn).SetValue("Tổng");
        }

        sheet.Row(HeaderRow).Style.Font.SetBold();
        for (var line = 0; line < Lines.Length; line++)
        {
            var (label, pick, isTotal) = Lines[line];
            var row = HeaderRow + 1 + line;
            sheet.Cell(row, 1).SetValue(label);
            for (var index = 0; index < reports.Count; index++)
            {
                sheet.Cell(row, index + 2).SetValue(pick(reports[index]));
            }

            if (reports.Count > 1)
            {
                sheet.Cell(row, totalColumn).SetValue(reports.Sum(pick));
            }

            sheet.Row(row).Style.NumberFormat.Format = MoneyFormat;
            sheet.Row(row).Style.Font.SetBold(isTotal);
        }

        sheet.SheetView.Freeze(HeaderRow, 1);

        // Dòng ghi chú ở đầu dài hơn các cột số nên không tính vào độ rộng
        sheet.ColumnsUsed().AdjustToContents(HeaderRow);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
