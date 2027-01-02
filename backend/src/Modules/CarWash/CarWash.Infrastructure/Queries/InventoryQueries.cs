using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using AppManagers.Shared.Common;
using CarWash.Application.Common;
using CarWash.Application.Inventory;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Inventory;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class InventoryQueries(AppDbContext dbContext) : IInventoryQueries
{
    // Như M08: mỗi lần 50 dòng, nút Xem thêm

    public async Task<StockListPage> ListStockAsync(BusinessLine businessLine, StockListFilter filter, CancellationToken cancellationToken)
    {
        var tracked = ProductsOf(businessLine).Where(product => product.IsStockTracked);

        // Tổng giá trị tồn cộng giá trị đã làm tròn của từng hàng; chỉ nạp hai cột
        var allStock = await tracked.Select(product => new { product.StockQuantity, product.CostPrice }).ToListAsync(cancellationToken);
        var totalStockValue = allStock.Sum(stock => StockLedger.StockValue(stock.StockQuantity, stock.CostPrice));

        var products = Filtered(tracked, filter);
        var totalCount = await products.CountAsync(cancellationToken);
        var rows = await products
            .OrderBy(product => product.Code)
            .Skip(filter.Page.Skip)
            .Take(filter.Page.Size)
            .ToListAsync(cancellationToken);
        var items = rows
            .Select(product => new StockItem(
                product.Id,
                product.Code,
                product.CategoryId,
                product.Name,
                product.Unit,
                product.StockQuantity,
                product.CostPrice,
                StockLedger.StockValue(product.StockQuantity, product.CostPrice)))
            .ToList();
        return new StockListPage(items, totalCount, filter.Page.Page, filter.Page.Size, totalStockValue);
    }

    public Task<bool> ProductExistsAsync(BusinessLine businessLine, long productId, CancellationToken cancellationToken) =>
        ProductsOf(businessLine).AnyAsync(product => product.Id == productId, cancellationToken);

    public async Task<StockMovementPage> ListMovementsAsync(long productId, PageRequest page, CancellationToken cancellationToken)
    {
        var movements = dbContext.Set<StockMovement>().AsNoTracking().Where(movement => movement.ProductId == productId);
        var totalCount = await movements.CountAsync(cancellationToken);
        // Biến động của hoá đơn đã xoá vẫn hiện mã, nhưng không mở được hoá đơn (F54)
        var rows = await movements
            .IgnoreQueryFilters()
            .OrderByDescending(movement => movement.Id)
            .Skip(page.Skip)
            .Take(page.Size)
            .Select(movement => new
            {
                Movement = movement,
                Invoice = dbContext.Set<Order>()
                    .Where(order => order.Id == movement.OrderId)
                    .Select(order => new { order.InvoiceCode, order.TrashEntryId })
                    .FirstOrDefault(),
                Document = dbContext.Set<StockDocument>()
                    .Where(document => document.Id == movement.StockDocumentId)
                    .Select(document => new { document.Code, IsInTrash = EF.Property<long?>(document, TrashModel.TrashEntryId) != null })
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        var items = rows
            .Select(row => new StockMovementListItem(
                row.Movement.Id,
                EnumDatabaseValues.From(row.Movement.Kind),
                row.Movement.Quantity,
                row.Movement.UnitCostPrice,
                row.Movement.StockQuantityAfter,
                row.Movement.CostPriceAfter,
                row.Invoice?.TrashEntryId is null ? row.Movement.OrderId : null,
                row.Invoice?.InvoiceCode,
                row.Document?.IsInTrash == true ? null : row.Movement.StockDocumentId,
                row.Document?.Code,
                row.Movement.CreatedAt))
            .ToList();
        return new StockMovementPage(items, totalCount, page.Page, page.Size);
    }

    public async Task<StockDocumentDetail?> FindStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken)
    {
        var document = await dbContext.Set<StockDocument>()
            .AsNoTracking()
            .Include(document => document.Lines)
            .SingleOrDefaultAsync(document => document.Id == stockDocumentId, cancellationToken);
        if (document is null)
        {
            return null;
        }

        var fundName = document.FundId is { } fundId
            ? await dbContext.Set<Fund>().Where(fund => fund.Id == fundId).Select(fund => fund.Name).SingleAsync(cancellationToken)
            : null;
        var fundEntry = await dbContext.Set<FundEntry>()
            .AsNoTracking()
            .Where(entry => entry.StockDocumentId == stockDocumentId)
            .Select(entry => new { entry.Id, entry.Code })
            .SingleOrDefaultAsync(cancellationToken);
        var productIds = document.Lines.Select(line => line.ProductId).Distinct().ToList();
        var products = await dbContext.Set<Product>()
            .AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        var userNames = await UserNames.LoadAsync(dbContext, [document.CreatedById, document.CancelledById], cancellationToken);

        return new StockDocumentDetail(
            document.Id,
            document.Code,
            EnumDatabaseValues.From(document.Kind),
            document.SupplierName,
            document.Note,
            document.TotalAmount,
            document.FundId,
            fundName,
            fundEntry?.Id,
            fundEntry?.Code,
            userNames[document.CreatedById],
            document.CreatedAt,
            EnumDatabaseValues.From(document.Status),
            document.CancelReason,
            document.CancelledById is { } cancelledById ? userNames[cancelledById] : null,
            document.CancelledAt,
            [.. document.Lines.OrderBy(line => line.Id).Select(line => new StockDocumentLineDetail(
                line.ProductId,
                products[line.ProductId].Code,
                products[line.ProductId].Name,
                products[line.ProductId].Unit,
                line.Quantity,
                line.BookQuantity,
                line.UnitPrice,
                line.LineAmount))]);
    }

    // M23: tìm tên không dấu hoặc mã như M03 (F10); danh mục cha gồm cả danh mục con như tab ở M03
    private IQueryable<Product> Filtered(IQueryable<Product> products, StockListFilter filter)
    {
        var text = NameRules.Normalize(filter.Search);
        if (text.Length > 0)
        {
            var unaccented = DiacriticsRemover.ToUnaccentedLowercase(text);
            var upper = text.ToUpperInvariant();
            products = products.Where(product => product.UnaccentedName.Contains(unaccented) || product.Code.Contains(upper));
        }

        if (filter.CategoryId is { } categoryId)
        {
            products = products.Where(product => product.CategoryId == categoryId
                || dbContext.Set<Category>().Any(category => category.Id == product.CategoryId && category.ParentId == categoryId));
        }

        return filter.Filter == StockFilters.OutOfStock ? products.Where(product => product.StockQuantity <= 0) : products;
    }

    private IQueryable<Product> ProductsOf(BusinessLine businessLine) =>
        dbContext.Set<Product>()
            .AsNoTracking()
            .Where(product => product.TrashEntryId == null)
            .Where(product => dbContext.Set<Category>().Any(category => category.Id == product.CategoryId && category.BusinessLine == businessLine));
}
