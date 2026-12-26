using CarWash.Application.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Sales;

/// <summary>Đọc dữ liệu bán hàng của mảng rửa xe (M03, M06). Api không biết mảng kinh doanh.</summary>
public sealed class SalesCatalogService(ISalesCatalogQueries queries, DefaultPaymentMethods defaultPaymentMethods)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task<SalesCatalog> GetCatalogAsync(CancellationToken cancellationToken) =>
        queries.GetCatalogAsync(CurrentBusinessLine, cancellationToken);

    public async Task<PaymentOptions> GetPaymentOptionsAsync(CancellationToken cancellationToken)
    {
        var options = await queries.GetPaymentOptionsAsync(CurrentBusinessLine, cancellationToken);
        if (options.PaymentMethods.Count > 0)
        {
            return options;
        }

        // Tiệm chưa có hình thức nào thì không thu tiền được
        await defaultPaymentMethods.EnsureAsync(cancellationToken);
        return await queries.GetPaymentOptionsAsync(CurrentBusinessLine, cancellationToken);
    }
}
