using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using CarWash.Application.Cashbook;
using CarWash.Application.Catalog;
using CarWash.Application.Sales;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class SalesCatalogQueries(AppDbContext dbContext) : ISalesCatalogQueries
{
    public async Task<SalesCatalog> GetCatalogAsync(BusinessLine businessLine, CancellationToken cancellationToken)
    {
        var categories = await dbContext.Set<Category>()
            .AsNoTracking()
            .NotInTrash()
            .Where(category => category.BusinessLine == businessLine)
            .ToListAsync(cancellationToken);
        var hiddenIds = categories.Where(category => category.IsHidden).Select(category => category.Id).ToHashSet();

        // T33: danh mục cha ẩn thì danh mục con cũng không hiện ở M03, dù con không tự ẩn
        var visible = categories
            .Where(category => !category.IsHidden && !(category.ParentId is { } parentId && hiddenIds.Contains(parentId)))
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Id)
            .ToList();
        var visibleIds = visible.Select(category => category.Id).ToList();

        var products = await dbContext.Set<Product>()
            .AsNoTracking()
            .NotInTrash()
            .Where(product => product.Status == ProductStatus.OnSale && visibleIds.Contains(product.CategoryId))
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);

        return new SalesCatalog(
            [.. visible.Select(category => new SalesCategory(category.Id, category.ParentId, category.Name, category.SortOrder))],
            [.. products.Select(product => new SalesProduct(
                product.Id,
                product.Code,
                product.CategoryId,
                product.Name,
                product.UnaccentedName,
                product.SalePrice,
                DiscountTypes.From(product.DiscountType),
                product.DiscountAmount,
                product.DiscountPercent,
                ProductPricing.DiscountedPrice(product.SalePrice, product.Discount),
                product.Unit,
                product.AllowsFractionalQuantity,
                product.RequiresPriceAtSale,
                product.IsStockTracked ? product.StockQuantity : null))]);
    }

    public async Task<PaymentOptions> GetPaymentOptionsAsync(BusinessLine businessLine, CancellationToken cancellationToken)
    {
        var methods = await dbContext.Set<PaymentMethod>()
            .AsNoTracking()
            .NotInTrash()
            .Where(method => method.IsActive)
            .OrderBy(method => method.SortOrder)
            .ThenBy(method => method.Id)
            .ToListAsync(cancellationToken);
        var accounts = await dbContext.Set<Fund>()
            .AsNoTracking()
            .NotInTrash()
            .Where(fund => fund.BusinessLine == businessLine && fund.Kind == FundKind.BankAccount && fund.IsActive)
            .OrderBy(fund => fund.Id)
            .Select(fund => new ReceivingAccount(fund.Id, fund.Name, fund.IsDefault))
            .ToListAsync(cancellationToken);

        return new PaymentOptions(
            [.. methods.Select(method => new PaymentOption(method.Id, method.Name, PaymentMethodKinds.From(method.Kind), method.DefaultFundId))],
            accounts);
    }
}
