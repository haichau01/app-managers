using CarWash.Application.Common;

namespace CarWash.Application.Inventory;

/// <summary>Lọc ở M23: Tất cả, hoặc Hết hoặc âm (tồn từ 0 trở xuống).</summary>
public static class StockFilters
{
    public const string All = "ALL";
    public const string OutOfStock = "OUT_OF_STOCK";

    public static bool IsKnown(string filter) => filter is All or OutOfStock;
}

/// <summary>
/// Bộ lọc M23. <see cref="Search"/>: tên không dấu hoặc mã. <see cref="CategoryId"/>: danh mục cha gồm cả danh mục con.
/// <see cref="Filter"/> là <see cref="StockFilters"/>. <see cref="Page"/> bắt đầu từ 1.
/// </summary>
public sealed record StockListFilter(string? Search, long? CategoryId, string Filter, PageRequest Page);

/// <summary>
/// Một trang M23: hàng đang theo dõi kho theo mã, kể cả hàng ngừng bán vì vẫn còn tồn; mỗi lần 50 hàng như M08.
/// <see cref="TotalStockValue"/> là tổng giá trị tồn của mọi hàng theo dõi kho, không đổi theo bộ lọc (như tổng nợ ở M21).
/// </summary>
public sealed record StockListPage(IReadOnlyList<StockItem> Items, int TotalCount, int Page, int PageSize, long TotalStockValue);

/// <summary>Một hàng ở M23. Giá trị tồn = làm tròn(tồn × giá vốn), âm khi tồn âm.</summary>
public sealed record StockItem(
    long ProductId,
    string Code,
    long CategoryId,
    string Name,
    string? Unit,
    decimal StockQuantity,
    decimal CostPrice,
    long StockValue);

/// <summary>
/// Một biến động ở lịch sử nhập xuất (F44). Loại là giá trị enum của bảng biến động kho. Số lượng có dấu: cộng vào kho là dương.
/// Biến động bán và huỷ bán có hoá đơn; biến động khác có phiếu kho.
/// </summary>
public sealed record StockMovementListItem(
    long Id,
    string Kind,
    decimal Quantity,
    decimal UnitCostPrice,
    decimal StockQuantityAfter,
    decimal CostPriceAfter,
    long? OrderId,
    string? InvoiceCode,
    long? StockDocumentId,
    string? StockDocumentCode,
    DateTimeOffset CreatedAt);

/// <summary>Mới nhất trước, mỗi lần một trang như M08.</summary>
public sealed record StockMovementPage(IReadOnlyList<StockMovementListItem> Items, int TotalCount, int Page, int PageSize);

/// <summary>
/// Chi tiết phiếu kho (M24). Loại là <see cref="StockDocumentKinds"/>. <see cref="FundEntryId"/>: phiếu chi tự tạo khi nhập hàng
/// trả từ quỹ. Chỉ phiếu nhập còn hiệu lực mới có nút Huỷ phiếu.
/// </summary>
public sealed record StockDocumentDetail(
    long Id,
    string Code,
    string Kind,
    string? SupplierName,
    string? Note,
    long TotalAmount,
    long? FundId,
    string? FundName,
    long? FundEntryId,
    string? FundEntryCode,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    string Status,
    string? CancelReason,
    string? CancelledByName,
    DateTimeOffset? CancelledAt,
    IReadOnlyList<StockDocumentLineDetail> Lines);

/// <summary>Kiểm kho, tồn ban đầu: <see cref="Quantity"/> là số đếm, <see cref="BookQuantity"/> là tồn sổ lúc lưu.</summary>
public sealed record StockDocumentLineDetail(
    long ProductId,
    string ProductCode,
    string ProductName,
    string? Unit,
    decimal Quantity,
    decimal? BookQuantity,
    long UnitPrice,
    long LineAmount);
