using CarWash.Application.Sales;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Sales;

/// <summary>Dữ liệu để bán ở M03, M06 cho cả hai vai trò; không có giá vốn hay số dư (mục 6 thiết kế source base, NT20).</summary>
internal static class SalesCatalogEndpoints
{
    public static IEndpointRouteBuilder MapSalesCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var sales = endpoints.MapGroup("/sales");

        sales.MapGet("/catalog", GetCatalogAsync);
        sales.MapGet("/payment-options", GetPaymentOptionsAsync);

        return endpoints;
    }

    private static Task<SalesCatalog> GetCatalogAsync(SalesCatalogService service, CancellationToken cancellationToken) =>
        service.GetCatalogAsync(cancellationToken);

    private static Task<PaymentOptions> GetPaymentOptionsAsync(SalesCatalogService service, CancellationToken cancellationToken) =>
        service.GetPaymentOptionsAsync(cancellationToken);
}
