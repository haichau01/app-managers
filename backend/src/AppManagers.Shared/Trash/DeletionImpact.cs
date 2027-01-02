using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AppManagers.Shared.Trash;

/// <summary>
/// Ảnh hưởng của một lần xoá hoặc khôi phục (mục 4.12). Đo trước và sau khi làm thật trong cùng transaction, nên số báo trước luôn
/// đúng bằng số sẽ đổi.
/// </summary>
/// <param name="Name">Tên hoặc mã của mục, cũng là chữ phải gõ lại.</param>
/// <param name="IsUsed">Đã có dữ liệu liên quan: phải gõ lại tên. Chưa dùng lần nào thì chỉ hỏi lại.</param>
/// <param name="KeptDocumentCount">Với mục dùng chung: số hoá đơn, phiếu còn ghi tên mục này và được giữ nguyên.</param>
/// <param name="Rows">Số bản ghi vào, hoặc ra khỏi, Thùng rác theo loại.</param>
/// <param name="Revenue">Trống khi doanh thu không đổi.</param>
/// <param name="Debt">Trống khi công nợ không đổi.</param>
/// <param name="IsOccupied">Phòng đang có người thuê.</param>
public sealed record DeletionImpact(
    string Name,
    bool IsUsed,
    long KeptDocumentCount,
    IReadOnlyList<AffectedRows> Rows,
    IReadOnlyList<AmountChange> Funds,
    RevenueChange? Revenue,
    AmountChange? Debt,
    IReadOnlyList<StockChange> Stock,
    bool IsOccupied = false)
{
    /// <summary>Dấu của bảng ảnh hưởng người dùng đã xem. Lúc xác nhận mà khác thì dữ liệu vừa đổi, phải xem lại.</summary>
    public string Fingerprint => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
        new { Name, IsUsed, KeptDocumentCount, Rows, Funds, Revenue, Debt, Stock, IsOccupied }))));
}

/// <param name="Type">Tên bảng, ví dụ orders.</param>
public sealed record AffectedRows(string Type, long Count);

public sealed record AmountChange(string Name, long Before, long After);

public sealed record StockChange(string Name, decimal Before, decimal After);

/// <param name="Change">Âm là giảm.</param>
/// <param name="FromMonth">Tháng đầu có doanh thu đổi, dạng 2026-12.</param>
public sealed record RevenueChange(long Change, string FromMonth, string ToMonth);

/// <summary>Số liệu chung tại một thời điểm trong transaction, để so trước và sau.</summary>
/// <param name="RevenueByMonth">Khoá dạng 2026-12.</param>
public sealed record BooksSnapshot(
    IReadOnlyDictionary<long, NamedAmount> Funds,
    IReadOnlyDictionary<string, long> RevenueByMonth,
    long Debt,
    IReadOnlyDictionary<long, NamedQuantity> Stock)
{
    public DeletionImpact CompareWith(
        BooksSnapshot after, string name, bool isUsed, long keptDocumentCount, IReadOnlyList<AffectedRows> rows, bool isOccupied = false)
    {
        var months = RevenueByMonth.Keys.Union(after.RevenueByMonth.Keys)
            .Select(month => (Month: month, Change: after.RevenueByMonth.GetValueOrDefault(month) - RevenueByMonth.GetValueOrDefault(month)))
            .Where(row => row.Change != 0)
            .OrderBy(row => row.Month, StringComparer.Ordinal)
            .ToList();
        return new DeletionImpact(
            name,
            isUsed,
            keptDocumentCount,
            rows,
            [.. Funds
                .Where(fund => after.Funds[fund.Key].Amount != fund.Value.Amount)
                .OrderBy(fund => fund.Key)
                .Select(fund => new AmountChange(fund.Value.Name, fund.Value.Amount, after.Funds[fund.Key].Amount))],
            months.Count == 0 ? null : new RevenueChange(months.Sum(row => row.Change), months[0].Month, months[^1].Month),
            Debt == after.Debt ? null : new AmountChange(string.Empty, Debt, after.Debt),
            [.. Stock
                .Where(product => after.Stock.TryGetValue(product.Key, out var later) && later.Quantity != product.Value.Quantity)
                .OrderBy(product => product.Key)
                .Select(product => new StockChange(product.Value.Name, product.Value.Quantity, after.Stock[product.Key].Quantity))],
            isOccupied);
    }
}

public sealed record NamedAmount(string Name, long Amount);

public sealed record NamedQuantity(string Name, decimal Quantity);
