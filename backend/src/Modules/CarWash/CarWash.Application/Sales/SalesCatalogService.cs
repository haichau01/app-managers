using CarWash.Domain.Common;

namespace CarWash.Application.Sales;

/// <summary>Đọc dữ liệu bán hàng của mảng rửa xe (M03, M06). Api không biết mảng kinh doanh (mục 1 thiết kế source base).</summary>
public sealed class SalesCatalogService(ISalesCatalogQueries queries)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task<SalesCatalog> GetCatalogAsync(CancellationToken cancellationToken) =>
        queries.GetCatalogAsync(CurrentBusinessLine, cancellationToken);

    public Task<PaymentOptions> GetPaymentOptionsAsync(CancellationToken cancellationToken) =>
        queries.GetPaymentOptionsAsync(CurrentBusinessLine, cancellationToken);
}
