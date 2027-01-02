using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

/// <summary>Phần đọc của danh mục và hàng hoá (tách đọc và ghi). Không theo dõi để sửa.</summary>
public interface ICatalogQueries
{
    /// <summary>Danh sách M10, theo thứ tự rồi theo id; kèm số hàng hoá đang bán trực tiếp trong từng danh mục.</summary>
    Task<IReadOnlyList<CategorySummary>> ListCategorySummariesAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Id các hàng hoá của mảng đã có trong đơn (mọi trạng thái) hoặc có biến động kho (M11: Xoá chỉ hiện khi chưa có).</summary>
    Task<IReadOnlySet<long>> ListProductIdsWithSalesAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Có dòng đơn nào (mọi trạng thái, F06) hoặc biến động kho nào dùng hàng hoá này; có thì không xoá để giữ lịch sử.</summary>
    Task<bool> ProductHasSalesAsync(long productId, CancellationToken cancellationToken);
}
