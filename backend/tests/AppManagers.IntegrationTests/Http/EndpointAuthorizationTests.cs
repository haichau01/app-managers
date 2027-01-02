using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Quyền của mọi API theo bảng 2.2 (F02). Mỗi API phải nằm trong đúng một danh sách:
/// mở cho người chưa đăng nhập, cả hai vai trò, chỉ chủ tiệm, hoặc phòng trọ (mục 17.2). Thêm API thì phải sửa danh sách này,
/// để quyền của nó luôn được xem xét.
/// </summary>
public sealed class EndpointAuthorizationTests(AppFactory factory) : IClassFixture<AppFactory>
{
    // Đăng xuất mở để phiên đã hết vẫn xoá được cookie; tên tiệm cho M01 chỉ trả tên. Không đọc hay ghi dữ liệu của ai
    private static readonly string[] AnonymousApiRoutes =
    [
        "GET /api/health",
        "GET /api/health/database",
        "GET /api/settings/shop-name",
        "GET /api/backups/imports/{importId:guid}",
        "POST /api/auth/login",
        "POST /api/auth/logout",
    ];

    private static readonly string[] SignedInApiRoutes =
    [
        "GET /api/auth/me",
        "GET /api/rental/access",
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
        "POST /api/car-wash/customers/{customerId:long}/allow-debt",
        "POST /api/car-wash/customers/{customerId:long}/disallow-debt",
        "POST /api/car-wash/customers/{customerId:long}/deactivate",
        "POST /api/car-wash/customers/{customerId:long}/activate",
        "POST /api/car-wash/debt-receipts/{debtReceiptId:long}/cancel",
        "GET /api/car-wash/reports/categories",
        "GET /api/car-wash/reports/products",
        "GET /api/car-wash/reports/products/{productId:long}/invoices",
        "GET /api/car-wash/reports/expenses",
        "GET /api/car-wash/exports/expenses",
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
        "GET /api/car-wash/trash",
        "POST /api/car-wash/trash",
        "GET /api/car-wash/trash/deletion-impact",
        "GET /api/car-wash/trash/{entryId:long}/restore-impact",
        "POST /api/car-wash/trash/{entryId:long}/restore",
        "DELETE /api/car-wash/trash/{entryId:long}",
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
        "GET /api/car-wash/expense-types",
        "POST /api/car-wash/expense-types",
        "PUT /api/car-wash/expense-types/{expenseTypeId:long}",
        "POST /api/car-wash/expense-types/{expenseTypeId:long}/deactivate",
        "POST /api/car-wash/expense-types/{expenseTypeId:long}/activate",
        "GET /api/car-wash/categories",
        "POST /api/car-wash/categories",
        "PUT /api/car-wash/categories/{categoryId:long}/name",
        "PUT /api/car-wash/categories/{categoryId:long}/parent",
        "POST /api/car-wash/categories/{categoryId:long}/hide",
        "POST /api/car-wash/categories/{categoryId:long}/show",
        "POST /api/car-wash/categories/{categoryId:long}/move-up",
        "POST /api/car-wash/categories/{categoryId:long}/move-down",
        "GET /api/car-wash/products",
        "GET /api/car-wash/products/{productId:long}",
        "POST /api/car-wash/products",
        "PUT /api/car-wash/products/{productId:long}",
        "POST /api/car-wash/products/{productId:long}/discontinue",
        "POST /api/car-wash/products/{productId:long}/resume",
        "POST /api/car-wash/products/{productId:long}/start-stock-tracking",
        "POST /api/car-wash/products/{productId:long}/stop-stock-tracking",
        "GET /api/settings/shop",
        "PUT /api/settings/shop",
        "GET /api/users",
        "POST /api/users",
        "PUT /api/users/{userId:long}",
        "POST /api/users/{userId:long}/lock",
        "POST /api/users/{userId:long}/unlock",
        "POST /api/users/{userId:long}/reset-password",
    ];

    // Vào được khu nào còn phải hỏi RentalAccess: RentalAccessEndpointsTests thử từng API với khu của người khác
    private static readonly string[] RentalUserApiRoutes =
    [
        "GET /api/rental/properties/{propertyId:long}",
        "PUT /api/rental/properties/{propertyId:long}",
        "GET /api/rental/properties/{propertyId:long}/rooms",
        "POST /api/rental/properties/{propertyId:long}/rooms",
        "GET /api/rental/properties/{propertyId:long}/rooms/{roomId:long}",
        "PUT /api/rental/properties/{propertyId:long}/rooms/{roomId:long}",
        "GET /api/rental/properties/{propertyId:long}/service-fees",
        "POST /api/rental/properties/{propertyId:long}/service-fees",
        "PUT /api/rental/properties/{propertyId:long}/service-fees/{serviceFeeId:long}",
        "GET /api/rental/properties/{propertyId:long}/funds",
        "POST /api/rental/properties/{propertyId:long}/funds",
        "PUT /api/rental/properties/{propertyId:long}/funds/{fundId:long}",
        "GET /api/rental/properties/{propertyId:long}/fund-entries",
        "GET /api/rental/properties/{propertyId:long}/fund-entries/{fundEntryId:long}",
        "POST /api/rental/properties/{propertyId:long}/fund-entries",
        "POST /api/rental/properties/{propertyId:long}/fund-entries/{fundEntryId:long}/cancel",
        "GET /api/rental/properties/{propertyId:long}/tenants",
        "POST /api/rental/properties/{propertyId:long}/tenants",
        "GET /api/rental/properties/{propertyId:long}/tenants/{tenantId:long}",
        "PUT /api/rental/properties/{propertyId:long}/tenants/{tenantId:long}",
        "GET /api/rental/properties/{propertyId:long}/tenants/{tenantId:long}/documents/{side}",
        "PUT /api/rental/properties/{propertyId:long}/tenants/{tenantId:long}/documents/{side}",
        "POST /api/rental/properties/{propertyId:long}/rooms/{roomId:long}/leases",
        "PUT /api/rental/properties/{propertyId:long}/leases/{leaseId:long}",
        "POST /api/rental/properties/{propertyId:long}/leases/{leaseId:long}/cancel",
        "POST /api/rental/properties/{propertyId:long}/leases/{leaseId:long}/deposits",
        "POST /api/rental/properties/{propertyId:long}/leases/{leaseId:long}/rent-receipts",
        "POST /api/rental/properties/{propertyId:long}/leases/{leaseId:long}/move-out/preview",
        "POST /api/rental/properties/{propertyId:long}/leases/{leaseId:long}/move-out",
        "POST /api/rental/properties/{propertyId:long}/leases/{leaseId:long}/move-out/cancel",
        "DELETE /api/rental/properties/{propertyId:long}/leases/{leaseId:long}/occupants/{tenantId:long}",
        "POST /api/rental/properties/{propertyId:long}/bills/preview",
        "GET /api/rental/properties/{propertyId:long}/trash",
        "POST /api/rental/properties/{propertyId:long}/trash",
        "GET /api/rental/properties/{propertyId:long}/trash/deletion-impact",
        "GET /api/rental/properties/{propertyId:long}/trash/{entryId:long}/restore-impact",
        "POST /api/rental/properties/{propertyId:long}/trash/{entryId:long}/restore",
        "DELETE /api/rental/properties/{propertyId:long}/trash/{entryId:long}",
        "GET /api/rental/properties/{propertyId:long}/meter-sheet",
        "GET /api/rental/properties/{propertyId:long}/bills",
        "POST /api/rental/properties/{propertyId:long}/bills",
        "GET /api/rental/properties/{propertyId:long}/bills/{billId:long}",
        "PUT /api/rental/properties/{propertyId:long}/bills/{billId:long}/adjustments",
        "POST /api/rental/properties/{propertyId:long}/bills/{billId:long}/cancel",
        "GET /api/rental/properties/{propertyId:long}/overview",
        "GET /api/rental/properties/{propertyId:long}/report",
        "GET /api/rental/properties/{propertyId:long}/report/excel",
    ];

    private static readonly string[] RentalAdministratorApiRoutes =
    [
        "GET /api/rental/admin/properties",
        "POST /api/rental/admin/properties",
        "POST /api/rental/admin/properties/{propertyId:long}/start-maintenance",
        "POST /api/rental/admin/properties/{propertyId:long}/end-maintenance",
        "DELETE /api/rental/admin/properties/{propertyId:long}/tenants/{tenantId:long}/documents",
        "GET /api/rental/admin/report",
        "GET /api/rental/admin/report/excel",
        "GET /api/rental/admin/audit-logs",
        "DELETE /api/rental/admin/properties/{propertyId:long}",
        "GET /api/rental/admin/trash",
        "GET /api/rental/admin/properties/{propertyId:long}/deletion-impact",
        "POST /api/rental/admin/trash/{propertyId:long}/restore",
        "DELETE /api/rental/admin/trash/{propertyId:long}",
        "GET /api/rental/properties/{propertyId:long}/audit-logs",
        "GET /api/rental/admin/managers",
        "POST /api/rental/admin/managers",
        "PUT /api/rental/admin/managers/{userId:long}",
        "POST /api/rental/admin/managers/{userId:long}/lock",
        "POST /api/rental/admin/managers/{userId:long}/unlock",
        "POST /api/rental/admin/managers/{userId:long}/reset-password",
        "GET /api/rental/admin/assignable-owners",
        "PUT /api/rental/admin/owners/{userId:long}/property",
        "DELETE /api/rental/admin/owners/{userId:long}/property",
    ];

    private static readonly string[] SuperAdminApiRoutes =
    [
        "GET /api/audit-logs",
        "GET /api/users/trash",
        "DELETE /api/users/{userId:long}",
        "POST /api/users/{userId:long}/restore",
        "GET /api/backups/last-downloads",
        "POST /api/backups/download",
        "POST /api/backups/compare",
        "POST /api/backups/import",
    ];

    [Fact]
    public void OnlyListedApiRoutesAllowAnonymousUsers() =>
        Assert.Equal(Sorted(AnonymousApiRoutes), Sorted(ApiRoutes(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)));

    [Fact]
    public void OnlyListedApiRoutesAreOwnerOnly() =>
        // Xoá mềm hàng hoá nằm trong nhóm của chủ tiệm nhưng siết thêm còn cấp cao nhất và quản trị
        Assert.Equal(Sorted(OwnerOnlyApiRoutes), Sorted(ApiRoutes(HasPolicy("Owner")).Except(ApiRoutes(HasPolicy("SuperAdmin")))));

    [Fact]
    public void OnlyListedApiRoutesAreForSuperAdmin() =>
        Assert.Equal(Sorted(SuperAdminApiRoutes), Sorted(ApiRoutes(HasPolicy("SuperAdmin"))));

    [Fact]
    public void OnlyListedApiRoutesAreForRentalUsers() =>
        Assert.Equal(Sorted(RentalUserApiRoutes.Concat(RentalAdministratorApiRoutes)), Sorted(ApiRoutes(HasPolicy("RentalUsers"))));

    [Fact]
    public void OnlyListedApiRoutesAreForRentalAdministrators() =>
        Assert.Equal(Sorted(RentalAdministratorApiRoutes), Sorted(ApiRoutes(HasPolicy("RentalAdministrators"))));

    // Endpoint rửa xe thêm sau cũng nằm trong nhóm, nên không quên được chính sách
    [Fact]
    public void EveryCarWashApiRouteRequiresCarWashUsers()
    {
        var carWashRoutes = ApiRoutes(_ => true).Where(IsCarWashRoute).ToList();

        Assert.NotEmpty(carWashRoutes);
        Assert.Equal(Sorted(carWashRoutes), Sorted(ApiRoutes(HasPolicy("CarWashUsers")).Where(IsCarWashRoute)));
    }

    [Fact]
    public void EveryApiRouteIsInExactlyOneList()
    {
        string[] listed =
            [.. AnonymousApiRoutes, .. SignedInApiRoutes, .. OwnerOnlyApiRoutes, .. RentalUserApiRoutes, .. RentalAdministratorApiRoutes, .. SuperAdminApiRoutes];

        Assert.Equal(listed.Length, listed.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(Sorted(listed), Sorted(ApiRoutes(_ => true)));
    }

    private static Func<RouteEndpoint, bool> HasPolicy(string policy) =>
        endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(authorize => authorize.Policy == policy);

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
