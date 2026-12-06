using System.Globalization;
using CarWash.Application.Receivables;
using CarWash.Domain.Common;

namespace CarWash.Application.Reports.Exports;

/// <summary>Báo cáo công nợ tại lúc xuất (F43, mục 10.6). Tổng còn nợ bằng tổng nợ ở M21.</summary>
public sealed class DebtReportExporter(ICustomerQueries customerQueries, ExportStamps stamps)
{
    public async Task<ExportDocument> CreateAsync(string createdByName, CancellationToken cancellationToken)
    {
        var stamp = await stamps.CreateAsync(createdByName, cancellationToken);
        var debtors = await customerQueries.ListDebtorsAsync(BusinessLine.CarWash, cancellationToken);

        var table = new ExportTable(
            [
                new("Khách", ExportColumnTypes.Text),
                new("Điện thoại", ExportColumnTypes.Text),
                new("Biển số", ExportColumnTypes.Text),
                new("Số hoá đơn nợ", ExportColumnTypes.Number),
                new("Còn nợ", ExportColumnTypes.Money),
                new("Nợ từ ngày", ExportColumnTypes.DateTime),
            ],
            [string.Create(CultureInfo.InvariantCulture, $"Số khách: {debtors.Count}"), null, null, null, debtors.Sum(debtor => debtor.RemainingDebt), null],
            [.. debtors.Select(debtor => (IReadOnlyList<object?>)
            [
                debtor.Name,
                debtor.Phone,
                debtor.LicensePlate,
                (decimal)debtor.OwedInvoiceCount,
                debtor.RemainingDebt,
                debtor.OldestDebtAt,
            ])],
            Notes: []);
        return new ExportDocument(
            $"CongNo_{ExportStamp.FileDate(stamp.Today)}",
            stamp.ShopName,
            "Công nợ",
            [stamp.CreatedLine],
            IsLandscape: false,
            [new ExportSection("Công nợ", [table])]);
    }
}
