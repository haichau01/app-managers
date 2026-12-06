using AppManagers.Shared.Common;
using CarWash.Application.Reports.Exports;
using ClosedXML.Excel;

namespace CarWash.Api.Exports;

/// <summary>
/// Ghi <see cref="ExportDocument"/> thành file Excel, mỗi phần một sheet (mục 10.1, 10.2). Số lưu dạng số, ngày lưu dạng ngày
/// để tính tiếp được; dòng tổng ngay dưới tiêu đề cột, cố định khi cuộn.
/// </summary>
internal static class ExcelExportWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private const string MoneyFormat = "#,##0";
    private const string FractionFormat = "#,##0.###";
    private const string DateTimeFormat = "dd/mm/yyyy hh:mm";

    public static byte[] Write(ExportDocument document)
    {
        using var workbook = new XLWorkbook();
        foreach (var section in document.Sections)
        {
            WriteSheet(workbook.AddWorksheet(section.Name), document, section);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteSheet(IXLWorksheet sheet, ExportDocument document, ExportSection section)
    {
        var row = 1;
        if (document.ShopName is { } shopName)
        {
            sheet.Cell(row++, 1).SetValue(shopName).Style.Font.SetBold();
        }

        sheet.Cell(row++, 1).SetValue(document.Title).Style.Font.SetBold();
        foreach (var line in document.HeaderLines)
        {
            sheet.Cell(row++, 1).SetValue(line);
        }

        var isFrozen = false;
        foreach (var table in section.Tables)
        {
            row++;
            for (var column = 0; column < table.Columns.Count; column++)
            {
                sheet.Cell(row, column + 1).SetValue(table.Columns[column].Header).Style.Font.SetBold().Border.SetBottomBorder(XLBorderStyleValues.Thin);
            }

            if (table.TotalRow is { } totalRow)
            {
                row++;
                WriteRow(sheet, row, table.Columns, totalRow);
                sheet.Row(row).Style.Font.SetBold();

                // Excel chỉ cố định được một lần mỗi sheet: lấy dòng tổng của bảng đầu tiên có dòng tổng
                if (!isFrozen)
                {
                    sheet.SheetView.FreezeRows(row);
                    isFrozen = true;
                }
            }

            foreach (var cells in table.Rows)
            {
                WriteRow(sheet, ++row, table.Columns, cells);
            }

            foreach (var note in table.Notes)
            {
                sheet.Cell(++row, 1).SetValue(note).Style.Font.SetItalic();
            }

            row++;
        }

        sheet.ColumnsUsed().AdjustToContents();
    }

    private static void WriteRow(IXLWorksheet sheet, int row, IReadOnlyList<ExportColumn> columns, IReadOnlyList<object?> cells)
    {
        for (var column = 0; column < columns.Count; column++)
        {
            WriteCell(sheet.Cell(row, column + 1), cells[column]);
        }
    }

    private static void WriteCell(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                return;
            case string text:
                cell.SetValue(text);
                return;
            case long money:
                cell.SetValue(money);
                cell.Style.NumberFormat.Format = MoneyFormat;
                return;
            case decimal number:
                cell.SetValue(number);
                cell.Style.NumberFormat.Format = number % 1 == 0 ? MoneyFormat : FractionFormat;
                return;
            case DateTimeOffset instant:
                cell.SetValue(VietnamClock.LocalTimeOf(instant));
                cell.Style.NumberFormat.Format = DateTimeFormat;
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(value), value.GetType(), "Ô của file xuất chỉ là chuỗi, long, decimal hoặc DateTimeOffset.");
        }
    }
}
