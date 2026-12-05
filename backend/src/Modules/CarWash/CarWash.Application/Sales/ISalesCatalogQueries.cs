using CarWash.Domain.Common;

namespace CarWash.Application.Sales;

/// <summary>Phần đọc để bán hàng (M03, M06). Không theo dõi để sửa.</summary>
public interface ISalesCatalogQueries
{
    Task<SalesCatalog> GetCatalogAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Hình thức đang dùng theo thứ tự; tài khoản đang dùng theo id.</summary>
    Task<PaymentOptions> GetPaymentOptionsAsync(BusinessLine businessLine, CancellationToken cancellationToken);
}
