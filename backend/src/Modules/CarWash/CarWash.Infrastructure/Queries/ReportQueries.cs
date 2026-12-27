using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Reports;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Inventory;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class ReportQueries(AppDbContext dbContext) : IReportQueries
{
    public async Task<IReadOnlyList<CategorySalesGroup>> ListCategorySalesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken)
    {
        var soldLines = SoldLines(businessLine, periodStart, periodEnd);
        var groups = await soldLines
            .GroupBy(sold => new { sold.Line.CategoryId, sold.Line.ParentCategoryId })
            .Select(group => new
            {
                group.Key.CategoryId,
                group.Key.ParentCategoryId,
                LastSoldAt = group.Max(sold => sold.SoldAt),
                Quantity = group.Sum(sold => sold.Line.Quantity),
                NetRevenue = group.Sum(sold => sold.Line.NetRevenue),
                CostAmount = group.Sum(sold => sold.Line.CostAmount),
                HasMissingCost = group.Max(sold => sold.IsMissingCost ? 1 : 0) == 1,
            })
            .ToListAsync(cancellationToken);

        // Tên ở lần bán cuối, lấy cho mọi nhóm trong một câu: hỏi riêng từng nhóm thì báo cáo hai năm mất hơn một phút
        var lastSales = await soldLines
            .Select(sold => new { sold.Line.CategoryId, sold.Line.ParentCategoryId, sold.Line.CategoryName, sold.Line.ParentCategoryName, sold.SoldAt, LineId = sold.Line.Id })
            .GroupBy(sale => new { sale.CategoryId, sale.ParentCategoryId })
            .Select(group => group.OrderByDescending(sale => sale.SoldAt).ThenByDescending(sale => sale.LineId).First())
            .ToListAsync(cancellationToken);

        // Join: nhóm vừa bị huỷ hết hoá đơn giữa hai câu thì không còn trong báo cáo
        return
        [
            .. groups.Join(
                lastSales,
                group => (group.CategoryId, group.ParentCategoryId),
                sale => (sale.CategoryId, sale.ParentCategoryId),
                (group, sale) => new CategorySalesGroup(
                    group.CategoryId,
                    sale.CategoryName,
                    group.ParentCategoryId,
                    sale.ParentCategoryName,
                    group.LastSoldAt,
                    new SoldAmounts(group.Quantity, group.NetRevenue, group.CostAmount, group.HasMissingCost))),
        ];
    }

    public async Task<IReadOnlyList<ProductSalesGroup>> ListProductSalesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        long? categoryId,
        long? parentCategoryId,
        CancellationToken cancellationToken)
    {
        var soldLines = InCategory(SoldLines(businessLine, periodStart, periodEnd), categoryId, parentCategoryId);
        var groups = await soldLines
            .GroupBy(sold => sold.Line.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Quantity = group.Sum(sold => sold.Line.Quantity),
                NetRevenue = group.Sum(sold => sold.Line.NetRevenue),
                CostAmount = group.Sum(sold => sold.Line.CostAmount),
                HasMissingCost = group.Max(sold => sold.IsMissingCost ? 1 : 0) == 1,
            })
            .ToListAsync(cancellationToken);
        var lastSales = await soldLines
            .Select(sold => new { sold.Line.ProductId, sold.Line.ProductCode, sold.Line.ProductName, sold.Line.Unit, sold.SoldAt, LineId = sold.Line.Id })
            .GroupBy(sale => sale.ProductId)
            .Select(group => group.OrderByDescending(sale => sale.SoldAt).ThenByDescending(sale => sale.LineId).First())
            .ToListAsync(cancellationToken);
        return
        [
            .. groups.Join(
                lastSales,
                group => group.ProductId,
                sale => sale.ProductId,
                (group, sale) => new ProductSalesGroup(
                    group.ProductId,
                    sale.ProductCode,
                    sale.ProductName,
                    sale.Unit,
                    new SoldAmounts(group.Quantity, group.NetRevenue, group.CostAmount, group.HasMissingCost))),
        ];
    }

    public async Task<(ProductInvoiceTotals Totals, IReadOnlyList<ProductInvoiceRow> Items)> ListProductInvoicesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        ProductInvoiceFilter filter,
        CancellationToken cancellationToken)
    {
        // M17: một hoá đơn có nhiều dòng của cùng hàng hoá thì cộng thành một dòng
        var invoices = InCategory(SoldLines(businessLine, periodStart, periodEnd), filter.CategoryId, filter.ParentCategoryId)
            .Where(sold => sold.Line.ProductId == filter.ProductId)
            .GroupBy(sold => new { sold.Line.OrderId, sold.InvoiceCode, sold.SoldAt })
            .Select(group => new
            {
                group.Key.OrderId,
                group.Key.InvoiceCode,
                group.Key.SoldAt,
                Quantity = group.Sum(sold => sold.Line.Quantity),
                ListAmount = group.Sum(sold => sold.Line.ListAmount),
                NetRevenue = group.Sum(sold => sold.Line.NetRevenue),
                Difference = group.Sum(sold => sold.Line.ListAmount - sold.Line.NetRevenue),
                CostAmount = group.Sum(sold => sold.Line.CostAmount),
                GrossProfit = group.Sum(sold => sold.Line.NetRevenue - sold.Line.CostAmount),
                HasMissingCost = group.Any(sold => sold.IsMissingCost),
            });

        var totals = await invoices
            .GroupBy(_ => 1)
            .Select(all => new ProductInvoiceTotals(
                all.Count(),
                all.Sum(invoice => invoice.Quantity),
                all.Sum(invoice => invoice.ListAmount),
                all.Sum(invoice => invoice.NetRevenue),
                all.Sum(invoice => invoice.Difference),
                all.Sum(invoice => invoice.CostAmount),
                all.Sum(invoice => invoice.GrossProfit),
                all.Any(invoice => invoice.HasMissingCost)))
            .SingleOrDefaultAsync(cancellationToken)
            ?? new ProductInvoiceTotals(0, 0, 0, 0, 0, 0, 0, false);

        var isAscending = filter.Direction == SortDirections.Ascending;
        var sorted = filter.Sort switch
        {
            ProductInvoiceSorts.Quantity => isAscending ? invoices.OrderBy(invoice => invoice.Quantity) : invoices.OrderByDescending(invoice => invoice.Quantity),
            ProductInvoiceSorts.ListAmount => isAscending ? invoices.OrderBy(invoice => invoice.ListAmount) : invoices.OrderByDescending(invoice => invoice.ListAmount),
            ProductInvoiceSorts.NetRevenue => isAscending ? invoices.OrderBy(invoice => invoice.NetRevenue) : invoices.OrderByDescending(invoice => invoice.NetRevenue),
            ProductInvoiceSorts.Difference => isAscending ? invoices.OrderBy(invoice => invoice.Difference) : invoices.OrderByDescending(invoice => invoice.Difference),
            ProductInvoiceSorts.CostAmount => isAscending ? invoices.OrderBy(invoice => invoice.CostAmount) : invoices.OrderByDescending(invoice => invoice.CostAmount),
            ProductInvoiceSorts.GrossProfit => isAscending ? invoices.OrderBy(invoice => invoice.GrossProfit) : invoices.OrderByDescending(invoice => invoice.GrossProfit),
            _ => isAscending ? invoices.OrderBy(invoice => invoice.SoldAt) : invoices.OrderByDescending(invoice => invoice.SoldAt),
        };
        // Cùng giá trị thì mới nhất trước, để chia trang không lặp hay sót dòng
        var page = await sorted
            .ThenByDescending(invoice => invoice.SoldAt)
            .ThenByDescending(invoice => invoice.OrderId)
            .Skip(filter.Page.Skip)
            .Take(filter.Page.Size)
            .ToListAsync(cancellationToken);
        return (totals, [.. page.Select(invoice => new ProductInvoiceRow(
            invoice.OrderId,
            invoice.InvoiceCode,
            invoice.SoldAt,
            invoice.Quantity,
            invoice.ListAmount,
            invoice.NetRevenue,
            invoice.Difference,
            invoice.CostAmount,
            invoice.GrossProfit,
            invoice.HasMissingCost))]);
    }

    public async Task<string?> FindCategoryNameAsync(BusinessLine businessLine, long categoryId, DateTimeOffset before, CancellationToken cancellationToken)
    {
        var lastSold = await SoldLines(businessLine, start: null, before)
            .Where(sold => sold.Line.CategoryId == categoryId || sold.Line.ParentCategoryId == categoryId)
            .OrderByDescending(sold => sold.SoldAt)
            .ThenByDescending(sold => sold.Line.Id)
            .Select(sold => sold.Line.CategoryId == categoryId ? sold.Line.CategoryName : sold.Line.ParentCategoryName)
            .FirstOrDefaultAsync(cancellationToken);
        return lastSold ?? await dbContext.Set<Category>()
            .Where(category => category.Id == categoryId && category.BusinessLine == businessLine)
            .Select(category => category.Name)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<(string Code, string Name)?> FindProductLabelAsync(BusinessLine businessLine, long productId, DateTimeOffset before, CancellationToken cancellationToken)
    {
        var lastSold = await SoldLines(businessLine, start: null, before)
            .Where(sold => sold.Line.ProductId == productId)
            .OrderByDescending(sold => sold.SoldAt)
            .ThenByDescending(sold => sold.Line.Id)
            .Select(sold => new { sold.Line.ProductCode, sold.Line.ProductName })
            .FirstOrDefaultAsync(cancellationToken);
        if (lastSold is not null)
        {
            return (lastSold.ProductCode, lastSold.ProductName);
        }

        var current = await dbContext.Set<Product>()
            .Where(product => product.Id == productId)
            .Select(product => new { product.Code, product.Name })
            .SingleOrDefaultAsync(cancellationToken);
        return current is null ? null : (current.Code, current.Name);
    }

    // Danh mục cha gồm các con: lọc theo danh mục và danh mục cha lưu lúc bán (4.5), nên tổng khớp dù hàng hoá đã chuyển danh mục.
    // Dòng con ở M15 gom theo cặp (con, cha lúc bán): con đã chuyển sang cha khác thì chỉ lấy phần bán dưới cha đang mở
    private static IQueryable<SoldLine> InCategory(IQueryable<SoldLine> lines, long? categoryId, long? parentCategoryId)
    {
        if (categoryId is not { } id)
        {
            return lines;
        }

        return parentCategoryId is { } parentId
            ? lines.Where(sold => sold.Line.CategoryId == id && sold.Line.ParentCategoryId == parentId)
            : lines.Where(sold => sold.Line.CategoryId == id || sold.Line.ParentCategoryId == id);
    }

    // 6.1 quy tắc 8: hoá đơn hoàn tất, theo lúc hoàn tất. 6.6 quy tắc 3: hàng theo dõi kho lúc bán (có biến động SALE của đơn)
    // mà giá vốn bằng 0 thì "Chưa có giá vốn"
    private IQueryable<SoldLine> SoldLines(BusinessLine businessLine, DateTimeOffset? start, DateTimeOffset end) =>
        from order in dbContext.Set<Order>().AsNoTracking()
        where order.BusinessLine == businessLine
            && order.Status == OrderStatus.Completed
            && (start == null || order.CompletedAt >= start)
            && order.CompletedAt < end
        join line in dbContext.Set<OrderLine>().AsNoTracking() on order.Id equals line.OrderId
        select new SoldLine
        {
            Line = line,
            InvoiceCode = order.InvoiceCode!,
            SoldAt = order.CompletedAt!.Value,
            IsMissingCost = line.CostAmount == 0 && dbContext.Set<StockMovement>().Any(movement =>
                movement.OrderId == order.Id && movement.ProductId == line.ProductId && movement.Kind == StockMovementKind.Sale),
        };

    public async Task<IReadOnlyList<GroupedExpense>> ListExpensesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken)
    {
        var entries =
            from entry in dbContext.Set<FundEntry>().AsNoTracking()
            join fund in dbContext.Set<Fund>() on entry.FundId equals fund.Id
            where fund.BusinessLine == businessLine
                && entry.Status == DocumentStatus.Active
                && entry.OccurredAt >= periodStart
                && entry.OccurredAt < periodEnd
            select new
            {
                entry.Id,
                entry.Code,
                entry.OccurredAt,
                entry.Description,
                entry.CreatedById,
                entry.Kind,
                entry.Amount,
                entry.ExpenseTypeId,
                entry.StockDocumentId,
                FundName = fund.Name,
            };

        var manualPayments = await (
            from row in entries
            where row.Kind == FundEntryKind.OtherOut
            join type in dbContext.Set<ExpenseType>() on row.ExpenseTypeId equals type.Id into types
            from type in types.DefaultIfEmpty()
            select new { row.Id, row.Code, row.OccurredAt, row.Description, row.CreatedById, row.FundName, row.Amount, GroupId = row.ExpenseTypeId, GroupName = (string?)type.Name })
            .ToListAsync(cancellationToken);

        // Phiếu chi nhập hàng bằng đúng tổng các dòng của phiếu nhập, nên chia theo danh mục không lệch đồng nào
        var purchases = await (
            from row in entries
            where row.Kind == FundEntryKind.StockPurchase
            join line in dbContext.Set<StockDocumentLine>() on row.StockDocumentId equals line.StockDocumentId
            join product in dbContext.Set<Product>() on line.ProductId equals product.Id
            join category in dbContext.Set<Category>() on product.CategoryId equals category.Id
            join topCategory in dbContext.Set<Category>() on category.ParentId ?? category.Id equals topCategory.Id
            where line.LineAmount > 0
            select new { row.Id, row.Code, row.OccurredAt, row.Description, row.CreatedById, row.FundName, GroupId = topCategory.Id, GroupName = topCategory.Name, Amount = line.LineAmount })
            .ToListAsync(cancellationToken);

        var userIds = manualPayments.Select(row => row.CreatedById).Concat(purchases.Select(row => row.CreatedById));
        var userNames = await UserNames.LoadAsync(dbContext, userIds.Select(id => (long?)id), cancellationToken);
        return
        [
            .. manualPayments.Select(row => new GroupedExpense(
                new ExpenseGroupKey(ExpenseSources.ExpenseType, row.GroupId, row.GroupName),
                new ExpenseEntry(row.Id, row.Code, row.OccurredAt, row.Description, row.FundName, userNames[row.CreatedById], row.Amount))),
            .. purchases
                .GroupBy(row => new { row.Id, row.GroupId })
                .Select(lines =>
                {
                    var first = lines.First();
                    return new GroupedExpense(
                        new ExpenseGroupKey(ExpenseSources.StockPurchase, first.GroupId, first.GroupName),
                        new ExpenseEntry(first.Id, first.Code, first.OccurredAt, first.Description, first.FundName, userNames[first.CreatedById], lines.Sum(line => line.Amount)));
                }),
        ];
    }

    private sealed class SoldLine
    {
        public required OrderLine Line { get; init; }

        public required string InvoiceCode { get; init; }

        public required DateTimeOffset SoldAt { get; init; }

        public required bool IsMissingCost { get; init; }
    }
}
