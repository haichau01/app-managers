using AppManagers.Shared.Auth;
using CarWash.Api.Cashbook;
using CarWash.Api.Catalog;
using CarWash.Api.Exports;
using CarWash.Api.Inventory;
using CarWash.Api.Receivables;
using CarWash.Api.Reports;
using CarWash.Api.Sales;
using CarWash.Api.Trash;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api;

/// <summary>Mọi API của module ở /api/car-wash/... (docs/code-conventions.md); Host gọi một lần ở Program.cs.</summary>
public static class CarWashEndpoints
{
    public static IEndpointRouteBuilder MapCarWashEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var carWash = endpoints.MapGroup("/api/car-wash").RequireAuthorization(AuthorizationPolicies.CarWashUsers);
        carWash.MapCategoryEndpoints();
        carWash.MapProductEndpoints();
        carWash.MapFundEndpoints();
        carWash.MapFundEntryEndpoints();
        carWash.MapPaymentMethodEndpoints();
        carWash.MapExpenseTypeEndpoints();
        carWash.MapCustomerEndpoints();
        carWash.MapDebtReceiptEndpoints();
        carWash.MapStockDocumentEndpoints();
        carWash.MapStockEndpoints();
        carWash.MapSalesCatalogEndpoints();
        carWash.MapOrderEndpoints();
        carWash.MapOfflineSyncEndpoints();
        carWash.MapReportEndpoints();
        carWash.MapOverviewEndpoints();
        carWash.MapExportEndpoints();
        carWash.MapTrashEndpoints();
        return endpoints;
    }
}
