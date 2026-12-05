using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

public interface ICategoryRepository
{
    /// <summary>Mọi thư mục của mảng, có theo dõi để sửa. Gọi sau khi đã khoá cây thư mục.</summary>
    Task<IReadOnlyList<Category>> ListForChangeAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Danh sách M10, theo thứ tự rồi theo id; kèm số sản phẩm đang bán trực tiếp trong từng thư mục.</summary>
    Task<IReadOnlyList<CategorySummary>> ListSummariesAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Số sản phẩm trực tiếp trong thư mục, kể cả ngừng bán.</summary>
    Task<int> CountProductsAsync(long categoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Có dòng hàng nào đã bán thuộc thư mục này lúc bán, ở cấp thư mục hay thư mục cha (bản sao trong dòng hàng, mục 9.3).
    /// Tính cả đơn đã huỷ: đơn vẫn giữ để tra cứu.
    /// </summary>
    Task<bool> HasSalesAsync(long categoryId, CancellationToken cancellationToken);

    void Add(Category category);

    void Remove(Category category);
}
