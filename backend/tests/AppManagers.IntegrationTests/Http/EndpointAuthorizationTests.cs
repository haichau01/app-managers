using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Quyền của mọi API theo bảng 2.2 (mục 6 thiết kế source base, F02). Mỗi API phải nằm trong đúng một danh sách:
/// mở cho người chưa đăng nhập, cả hai vai trò, hoặc chỉ chủ tiệm. Thêm API thì phải sửa danh sách này,
/// để quyền của nó luôn được xem xét.
/// </summary>
public sealed class EndpointAuthorizationTests(AppFactory factory) : IClassFixture<AppFactory>
{
    // Đăng xuất mở để phiên đã hết vẫn xoá được cookie; tên tiệm cho M01 chỉ trả tên. Không đọc hay ghi dữ liệu của ai
    private static readonly string[] AnonymousApiRoutes =
    [
        "GET /api/health",
        "GET /api/settings/shop-name",
        "POST /api/auth/login",
        "POST /api/auth/logout",
    ];

    private static readonly string[] SignedInApiRoutes =
    [
        "GET /api/auth/me",
        "POST /api/auth/change-password",
        "POST /api/car-wash/debt-receipts",
        "GET /api/car-wash/customers",
        "GET /api/car-wash/customers/phone-matches",
        "GET /api/car-wash/customers/{customerId:long}",
        "POST /api/car-wash/customers",
        "PUT /api/car-wash/customers/{customerId:long}",
        "GET /api/car-wash/sales/catalog",
        "GET /api/car-wash/sales/payment-options",
        "POST /api/car-wash/orders/drafts",
        "POST /api/car-wash/orders/checkout",
        "POST /api/car-wash/orders/offline-checkout",
        "GET /api/car-wash/sales/sync-info",
        "GET /api/car-wash/orders",
        "GET /api/car-wash/overview",
        "GET /api/car-wash/orders/{orderId:long}",
        "POST /api/car-wash/orders/{orderId:long}/cancel-draft",
    ];

    private static readonly string[] OwnerOnlyApiRoutes =
    [
        "GET /api/audit-logs",
        "POST /api/car-wash/customers/{customerId:long}/allow-debt",
        "POST /api/car-wash/customers/{customerId:long}/disallow-debt",
        "POST /api/car-wash/customers/{customerId:long}/deactivate",
        "POST /api/car-wash/customers/{customerId:long}/activate",
        "POST /api/car-wash/debt-receipts/{debtReceiptId:long}/cancel",
        "GET /api/car-wash/reports/categories",
        "GET /api/car-wash/reports/products",
        "GET /api/car-wash/reports/products/{productId:long}/invoices",
        "GET /api/car-wash/exports/funds",
        "GET /api/car-wash/exports/report-categories",
        "GET /api/car-wash/exports/report-products",
        "GET /api/car-wash/exports/report-products/{productId:long}/invoices",
        "GET /api/car-wash/exports/debts",
        "GET /api/car-wash/exports/stock",
        "GET /api/car-wash/pending-orders",
        "GET /api/car-wash/pending-orders/count",
        "GET /api/car-wash/pending-orders/{pendingOrderId:long}",
        "POST /api/car-wash/pending-orders/{pendingOrderId:long}/record",
        "POST /api/car-wash/pending-orders/{pendingOrderId:long}/discard",
        "GET /api/car-wash/stock",
        "GET /api/car-wash/stock/{productId:long}/movements",
        "GET /api/car-wash/stock-documents/{stockDocumentId:long}",
        "POST /api/car-wash/stock-documents",
        "POST /api/car-wash/stock-documents/{stockDocumentId:long}/cancel",
        "GET /api/car-wash/orders/{orderId:long}/fund-entries",
        "POST /api/car-wash/orders/{orderId:long}/cancel-invoice",
        "POST /api/car-wash/orders/{orderId:long}/cancel-and-recreate",
        "GET /api/car-wash/funds",
        "GET /api/car-wash/funds/balances",
        "PUT /api/car-wash/funds/{fundId:long}/opening",
        "GET /api/car-wash/fund-entries",
        "GET /api/car-wash/fund-entries/{fundEntryId:long}",
        "POST /api/car-wash/fund-entries",
        "POST /api/car-wash/fund-entries/{fundEntryId:long}/cancel",
        "POST /api/car-wash/funds",
        "PUT /api/car-wash/funds/{fundId:long}",
        "POST /api/car-wash/funds/{fundId:long}/set-default",
        "POST /api/car-wash/funds/{fundId:long}/deactivate",
        "POST /api/car-wash/funds/{fundId:long}/activate",
        "GET /api/car-wash/payment-methods",
        "POST /api/car-wash/payment-methods",
        "PUT /api/car-wash/payment-methods/{paymentMethodId:long}",
        "POST /api/car-wash/payment-methods/{paymentMethodId:long}/deactivate",
        "POST /api/car-wash/payment-methods/{paymentMethodId:long}/activate",
        "GET /api/car-wash/categories",
        "POST /api/car-wash/categories",
        "PUT /api/car-wash/categories/{categoryId:long}/name",
        "PUT /api/car-wash/categories/{categoryId:long}/parent",
        "POST /api/car-wash/categories/{categoryId:long}/hide",
        "POST /api/car-wash/categories/{categoryId:long}/show",
        "POST /api/car-wash/categories/{categoryId:long}/move-up",
        "POST /api/car-wash/categories/{categoryId:long}/move-down",
        "DELETE /api/car-wash/categories/{categoryId:long}",
        "GET /api/car-wash/products",
        "GET /api/car-wash/products/{productId:long}",
        "POST /api/car-wash/products",
        "PUT /api/car-wash/products/{productId:long}",
        "POST /api/car-wash/products/{productId:long}/discontinue",
        "POST /api/car-wash/products/{productId:long}/resume",
        "POST /api/car-wash/products/{productId:long}/start-stock-tracking",
        "POST /api/car-wash/products/{productId:long}/stop-stock-tracking",
        "DELETE /api/car-wash/products/{productId:long}",
        "GET /api/settings/shop",
        "PUT /api/settings/shop",
        "GET /api/users",
        "POST /api/users",
        "PUT /api/users/{userId:long}",
        "POST /api/users/{userId:long}/lock",
        "POST /api/users/{userId:long}/unlock",
        "POST /api/users/{userId:long}/reset-password",
    ];

    [Fact]
    public void OnlyListedApiRoutesAllowAnonymousUsers() =>
        Assert.Equal(Sorted(AnonymousApiRoutes), Sorted(ApiRoutes(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)));

    [Fact]
    public void OnlyListedApiRoutesAreOwnerOnly() =>
        Assert.Equal(Sorted(OwnerOnlyApiRoutes), Sorted(ApiRoutes(IsOwnerOnly)));

    // Endpoint rửa xe thêm sau cũng nằm trong nhóm, nên không quên được chính sách (L4)
    [Fact]
    public void EveryCarWashApiRouteRequiresCarWashUsers()
    {
        var carWashRoutes = ApiRoutes(_ => true).Where(IsCarWashRoute).ToList();

        Assert.NotEmpty(carWashRoutes);
        Assert.Equal(Sorted(carWashRoutes), Sorted(ApiRoutes(RequiresCarWashUsers).Where(IsCarWashRoute)));
    }

    [Fact]
    public void EveryApiRouteIsInExactlyOneList()
    {
        var listed = AnonymousApiRoutes.Concat(SignedInApiRoutes).Concat(OwnerOnlyApiRoutes).ToList();

        Assert.Equal(listed.Count, listed.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(Sorted(listed), Sorted(ApiRoutes(_ => true)));
    }

    private static bool IsOwnerOnly(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(authorize => authorize.Policy == "Owner");

    private static bool RequiresCarWashUsers(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(authorize => authorize.Policy == "CarWashUsers");

    private static bool IsCarWashRoute(string route) => route.Contains(" /api/car-wash/", StringComparison.Ordinal);

    private IEnumerable<string> ApiRoutes(Func<RouteEndpoint, bool> predicate) =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(predicate)
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                .Select(method => $"{method} /{endpoint.RoutePattern.RawText?.Trim('/')}"))
            .Where(route => route.Contains(" /api", StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<string> Sorted(IEnumerable<string> routes) => routes.Order(StringComparer.Ordinal);
}
