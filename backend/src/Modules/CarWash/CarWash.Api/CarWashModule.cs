using AppManagers.Shared.Abstractions;
using CarWash.Api.Trash;
using CarWash.Application.Trash;
using CarWash.Application.Cashbook;
using CarWash.Application.Catalog;
using CarWash.Application.Inventory;
using CarWash.Application.Receivables;
using CarWash.Application.Reports;
using CarWash.Application.Reports.Exports;
using CarWash.Application.Sales;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Api;

/// <summary>Use case của CarWash; Host gọi một lần ở Program.cs.</summary>
public static class CarWashModule
{
    public static IServiceCollection AddCarWashModule(this IServiceCollection services)
    {
        // Thứ tự nạp dữ liệu ban đầu không quan trọng: hai phân hệ không dùng dữ liệu của nhau
        services.AddScoped<IInitialDataSeeder, CatalogInitialDataSeeder>();
        services.AddScoped<IInitialDataSeeder, CashbookInitialDataSeeder>();
        services.AddScoped<CategoryTreeLock>();
        services.AddScoped<CategoryAdministrationService>();
        services.AddScoped<ProductAdministrationService>();
        services.AddScoped<CashbookSettingsLock>();
        services.AddScoped<DefaultPaymentMethods>();
        services.AddScoped<FundAdministrationService>();
        services.AddScoped<CashbookBalanceService>();
        services.AddScoped<ManualFundEntryService>();
        services.AddScoped<FundEntryViewService>();
        services.AddScoped<PaymentMethodAdministrationService>();
        services.AddScoped<ExpenseTypeAdministrationService>();
        services.AddScoped<CustomerService>();
        services.AddScoped<DebtCollectionService>();
        services.AddScoped<DebtReceiptCancellationService>();
        services.AddScoped<SalesCatalogService>();
        services.AddScoped<SoldProducts>();
        services.AddScoped<OrderStock>();
        services.AddScoped<StockDocumentService>();
        services.AddScoped<StockViewService>();
        services.AddScoped<OrderLocks>();
        services.AddScoped<DraftContentBuilder>();
        services.AddScoped<ReceivingFunds>();
        services.AddScoped<PaymentParts>();
        services.AddScoped<SaveDraftHandler>();
        services.AddScoped<CheckoutHandler>();
        services.AddScoped<OfflineCheckoutHandler>();
        services.AddScoped<PendingOrderService>();
        services.AddScoped<CancelInvoiceHandler>();
        services.AddScoped<TrashService>();
        services.AddHostedService<TrashCleanupWorker>();
        services.AddScoped<CancelDraftHandler>();
        services.AddScoped<OrderViewService>();
        services.AddScoped<OrderListService>();
        services.AddScoped<SalesReportService>();
        services.AddScoped<ExpenseReportService>();
        services.AddScoped<OverviewService>();
        services.AddScoped<ExportStamps>();
        services.AddScoped<FundReportExporter>();
        services.AddScoped<SalesReportExporter>();
        services.AddScoped<ExpenseReportExporter>();
        services.AddScoped<DebtReportExporter>();
        services.AddScoped<StockReportExporter>();
        return services;
    }
}
