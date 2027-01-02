using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Abstractions;
using CarWash.Application.Trash;
using CarWash.Infrastructure.Trash;
using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Application.Catalog;
using CarWash.Application.Inventory;
using CarWash.Application.Receivables;
using CarWash.Application.Reports;
using CarWash.Application.Sales;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Sales;
using CarWash.Infrastructure.Queries;
using CarWash.Infrastructure.Repositories.Cashbook;
using CarWash.Infrastructure.Repositories.Catalog;
using CarWash.Infrastructure.Repositories.Inventory;
using CarWash.Infrastructure.Repositories.Receivables;
using CarWash.Infrastructure.Repositories.Sales;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Infrastructure;

public static class CarWashInfrastructureSetup
{
    public static IServiceCollection AddCarWashInfrastructure(this IServiceCollection services)
    {
        // Bảng của CarWash nằm chung AppDbContext để ghi trong một transaction
        services.AddSingleton(new EntityConfigurationAssembly(typeof(CarWashInfrastructureSetup).Assembly));
        // Hai máy ghi cùng lúc, kiểm tra trong code cùng qua: ràng buộc chặn lần sau, người dùng thấy câu như khi code chặn
        services.AddSingleton(new KnownConstraint("ux_categories_name_business_line_parent_id", CategoryErrors.NameTaken));
        // Chỉ vi phạm khi xoá hẳn hàng hoá đã có trong đơn; TrashRepository kiểm tra trước nên đây là chốt cuối
        services.AddSingleton(new KnownConstraint("fk_order_lines_product_id", ProductErrors.HasSales));

        services.AddSingleton(new KnownConstraint("ux_funds_name_business_line", CashbookErrors.FundNameTaken));
        services.AddSingleton(new KnownConstraint("ux_payment_methods_name", CashbookErrors.PaymentMethodNameTaken));
        services.AddSingleton(new KnownConstraint("ux_expense_types_name", CashbookErrors.ExpenseTypeNameTaken));
        // Cùng mã lần thanh toán mà khác mã chống trùng của đơn là lỗi phía app
        services.AddSingleton(new KnownConstraint("ux_orders_payment_attempt_id", SalesErrors.PaymentAttemptReused));

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IFundRepository, FundRepository>();
        services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
        services.AddScoped<IExpenseTypeRepository, ExpenseTypeRepository>();
        services.AddScoped<ICatalogQueries, CatalogQueries>();
        services.AddScoped<ICashbookQueries, CashbookQueries>();
        services.AddScoped<IInventoryQueries, InventoryQueries>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICustomerQueries, CustomerQueries>();
        services.AddScoped<IDebtReceiptRepository, DebtReceiptRepository>();
        services.AddScoped<ISalesCatalogQueries, SalesCatalogQueries>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IPendingOrderRepository, PendingOrderRepository>();
        services.AddScoped<IFundEntryRepository, FundEntryRepository>();
        services.AddScoped<IStockMovementRepository, StockMovementRepository>();
        services.AddScoped<IStockDocumentRepository, StockDocumentRepository>();
        services.AddScoped<ISalesQueries, SalesQueries>();
        services.AddScoped<IPendingOrderQueries, PendingOrderQueries>();
        services.AddScoped<IReportQueries, ReportQueries>();
        services.AddScoped<ITrashRepository, TrashRepository>();
        services.AddScoped<ICarWashRowLocks, CarWashRowLocks>();
        services.AddScoped<ITestDataEraser, CarWashTestDataEraser>();
        services.AddSingleton(CarWashBackup.Data);
        return services;
    }
}
