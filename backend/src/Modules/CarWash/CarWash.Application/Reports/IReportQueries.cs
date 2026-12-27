using CarWash.Domain.Common;

namespace CarWash.Application.Reports;

/// <summary>
/// Phần đọc của báo cáo doanh thu (M15–M17). Chỉ tính hoá đơn hoàn tất trong [periodStart, periodEnd) theo lúc hoàn tất; đơn lưu tạm và
/// đã huỷ không tính (6.1 quy tắc 8).
/// </summary>
public interface IReportQueries
{
    Task<IReadOnlyList<CategorySalesGroup>> ListCategorySalesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken);

    /// <param name="categoryId">Danh mục lúc bán; danh mục cha gồm các con. Trống là mọi danh mục.</param>
    /// <param name="parentCategoryId">Có khi mở dòng danh mục con ở M15: chỉ phần bán khi con nằm dưới cha này.</param>
    Task<IReadOnlyList<ProductSalesGroup>> ListProductSalesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        long? categoryId,
        long? parentCategoryId,
        CancellationToken cancellationToken);

    Task<(ProductInvoiceTotals Totals, IReadOnlyList<ProductInvoiceRow> Items)> ListProductInvoicesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        ProductInvoiceFilter filter,
        CancellationToken cancellationToken);

    /// <summary>Tên danh mục ở lần bán cuối trước <paramref name="before"/>; chưa bán lần nào thì tên hiện tại; không có thì trống.</summary>
    Task<string?> FindCategoryNameAsync(BusinessLine businessLine, long categoryId, DateTimeOffset before, CancellationToken cancellationToken);

    /// <summary>Mã, tên hàng ở lần bán cuối trước <paramref name="before"/>; chưa bán lần nào thì hiện tại; không có thì trống.</summary>
    Task<(string Code, string Name)?> FindProductLabelAsync(BusinessLine businessLine, long productId, DateTimeOffset before, CancellationToken cancellationToken);

    /// <summary>
    /// Khoản chi trong kỳ theo giờ của phiếu (6.1 quy tắc 22): phiếu chi tay theo loại chi, phiếu chi nhập hàng chia theo danh mục
    /// cấp 1 hiện tại của hàng. Không có phiếu đã huỷ, chuyển quỹ, hoàn tiền.
    /// </summary>
    Task<IReadOnlyList<GroupedExpense>> ListExpensesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken);
}
