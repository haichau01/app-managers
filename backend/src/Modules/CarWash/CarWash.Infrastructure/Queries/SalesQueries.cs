using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Common;
using CarWash.Application.Catalog;
using CarWash.Application.Common;
using CarWash.Application.Sales;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using CarWash.Infrastructure.Repositories.Receivables;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class SalesQueries(AppDbContext dbContext) : ISalesQueries
{
    // M08: máy tính 50 dòng mỗi trang; điện thoại cuộn để tải thêm từng 50 dòng

    public async Task<OrderListPage> ListOrdersAsync(OrderListFilter filter, DateOnly? cashierToday, CancellationToken cancellationToken)
    {
        var orders = Filtered(filter, cashierToday);
        var count = await orders.CountAsync(cancellationToken);
        var amount = filter.Tab == OrderListTabs.Cancelled ? 0 : await orders.SumAsync(order => order.AmountDue, cancellationToken);
        long? paymentMethodAmount = filter.PaymentMethodId is { } methodId
            ? await dbContext.Set<Payment>()
                .Where(payment => payment.PaymentMethodId == methodId && orders.Any(order => order.Id == payment.OrderId))
                .SumAsync(payment => payment.Amount, cancellationToken)
            : null;
        var isFiltered = !string.IsNullOrWhiteSpace(filter.Search) || filter.PaymentMethodId is not null || filter.IsOwingOnly;
        var owed = InvoiceDebts.All(dbContext, BusinessLine.CarWash);
        var remainingDebtAmount = filter.Tab == OrderListTabs.Invoices
            ? await owed.Where(debt => orders.Any(order => order.Id == debt.OrderId)).SumAsync(debt => (long?)debt.Remaining, cancellationToken) ?? 0
            : 0;

        var page = await Sorted(orders, filter.Tab)
            .Skip(filter.Page.Skip)
            .Take(filter.Page.Size)
            .ToListAsync(cancellationToken);
        var pageIds = page.Select(order => order.Id).ToList();
        var methodNames = (await dbContext.Set<Payment>()
                .AsNoTracking()
                .Where(payment => pageIds.Contains(payment.OrderId))
                .OrderBy(payment => payment.Id)
                .Select(payment => new { payment.OrderId, payment.PaymentMethodName })
                .ToListAsync(cancellationToken))
            .GroupBy(payment => payment.OrderId)
            .ToDictionary(group => group.Key, group => group.Select(payment => payment.PaymentMethodName).ToList());
        var remainingDebts = await owed
            .Where(debt => pageIds.Contains(debt.OrderId))
            .ToDictionaryAsync(debt => debt.OrderId, debt => debt.Remaining, cancellationToken);

        var items = page.Select(order => new OrderListItem(
            order.Id,
            order.OrderCode,
            order.InvoiceCode,
            OrderStatuses.From(order.Status),
            order.LicensePlate,
            order.CustomerName,
            order.AmountDue,
            order.CreatedAt,
            order.CompletedAt,
            order.CancelledAt,
            order.CancelReason,
            methodNames.GetValueOrDefault(order.Id) ?? [],
            remainingDebts.GetValueOrDefault(order.Id))).ToList();
        return new OrderListPage(
            items,
            new OrderListSummary(count, amount, paymentMethodAmount, isFiltered, remainingDebtAmount),
            filter.Page.Page,
            filter.Page.Size);
    }

    public async Task<OrderDetail?> FindOrderAsync(long orderId, CancellationToken cancellationToken)
    {
        var order = await dbContext.Set<Order>().AsNoTracking().SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var lines = await dbContext.Set<OrderLine>()
            .AsNoTracking()
            .Where(line => line.OrderId == orderId)
            .OrderBy(line => line.SortOrder)
            .Join(
                dbContext.Set<Product>(),
                line => line.ProductId,
                product => product.Id,
                (line, product) => new { Line = line, product.AllowsFractionalQuantity, product.RequiresPriceAtSale })
            .ToListAsync(cancellationToken);
        var payments = await dbContext.Set<Payment>()
            .AsNoTracking()
            .Where(payment => payment.OrderId == orderId)
            .OrderBy(payment => payment.Id)
            .Join(dbContext.Set<Fund>(), payment => payment.FundId, fund => fund.Id, (payment, fund) =>
                new PaymentDetail(payment.Id, payment.PaymentMethodName, fund.Id, fund.Name, payment.Amount))
            .ToListAsync(cancellationToken);
        var debtCollections = await dbContext.Set<DebtAllocation>()
            .AsNoTracking()
            .Where(allocation => allocation.OrderId == orderId)
            .OrderBy(allocation => allocation.Id)
            .Join(
                dbContext.Set<DebtReceipt>().Where(receipt => receipt.Status == DocumentStatus.Active),
                allocation => allocation.DebtReceiptId,
                receipt => receipt.Id,
                (allocation, receipt) => new { receipt.FundId, allocation.Amount })
            .Join(dbContext.Set<Fund>(), row => row.FundId, fund => fund.Id, (row, fund) =>
                new DebtCollectionDetail(fund.Id, fund.Name, row.Amount))
            .ToListAsync(cancellationToken);
        var remainingDebt = order.CustomerId is { } customerId
            ? await InvoiceDebts.Of(dbContext, customerId)
                .Where(debt => debt.OrderId == orderId)
                .Select(debt => debt.Remaining)
                .SingleOrDefaultAsync(cancellationToken)
            : 0;
        var names = await UserNames.LoadAsync(dbContext, [order.CreatedById, order.CollectedById, order.CancelledById], cancellationToken);

        return new OrderDetail(
            order.Id,
            order.OrderCode,
            order.InvoiceCode,
            order.ClientOrderId,
            OrderStatuses.From(order.Status),
            order.Version,
            order.LicensePlate,
            order.CustomerName,
            order.CustomerPhone,
            order.TotalListAmount,
            order.TotalLineAmount,
            DiscountTypes.From(order.OrderDiscountType),
            order.OrderDiscountPercent,
            order.OrderDiscountAmount,
            order.AmountDue,
            order.CashReceived,
            order.ChangeAmount,
            order.CustomerId,
            order.DebtAmount,
            order.CreatedAt,
            names[order.CreatedById],
            order.CompletedAt,
            order.CollectedById,
            NameOf(names, order.CollectedById),
            order.CancelledAt,
            NameOf(names, order.CancelledById),
            order.CancelReason,
            order.RecreatedFromOrderId,
            [.. lines.Select(row => new OrderLineDetail(
                row.Line.Id,
                row.Line.ProductId,
                row.Line.ProductCode,
                row.Line.ProductName,
                row.Line.Unit,
                row.Line.CategoryName,
                row.Line.Quantity,
                row.Line.UnitPrice,
                LineDiscountTypes.From(row.Line.DiscountType),
                row.Line.DiscountAmount,
                row.Line.DiscountPercent,
                row.Line.DiscountedPrice,
                row.Line.ListAmount,
                row.Line.LineAmount,
                row.Line.AllocatedOrderDiscount,
                row.Line.NetRevenue,
                row.Line.Note,
                row.AllowsFractionalQuantity,
                row.RequiresPriceAtSale))],
            payments,
            debtCollections,
            remainingDebt);
    }

    public async Task<IReadOnlyList<OrderFundEntry>> ListOrderFundEntriesAsync(long orderId, CancellationToken cancellationToken)
    {
        var entries = await dbContext.Set<FundEntry>()
            .AsNoTracking()
            .Where(entry => entry.OrderId == orderId)
            .OrderBy(entry => entry.Id)
            .Join(dbContext.Set<Fund>(), entry => entry.FundId, fund => fund.Id, (entry, fund) => new { Entry = entry, FundName = fund.Name })
            .ToListAsync(cancellationToken);
        return [.. entries.Select(row => new OrderFundEntry(
            row.Entry.Id,
            row.Entry.Code,
            EnumDatabaseValues.From(row.Entry.Kind),
            EnumDatabaseValues.From(row.Entry.Direction),
            row.FundName,
            row.Entry.Amount,
            row.Entry.OccurredAt,
            EnumDatabaseValues.From(row.Entry.Status)))];
    }

    public async Task<IReadOnlyList<DeletedInvoice>> ListDeletedInvoicesAsync(DateTimeOffset deletedAfter, CancellationToken cancellationToken)
    {
        var orders = await dbContext.Set<Order>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(order => order.BusinessLine == BusinessLine.CarWash && order.DeletedAt > deletedAfter)
            .OrderByDescending(order => order.DeletedAt)
            .ThenByDescending(order => order.Id)
            .ToListAsync(cancellationToken);
        var names = await UserNames.LoadAsync(dbContext, orders.Select(order => order.DeletedById), cancellationToken);
        return [.. orders.Select(order => new DeletedInvoice(
            order.Id,
            order.InvoiceCode!,
            order.LicensePlate,
            order.CustomerName,
            order.AmountDue,
            order.CompletedAt!.Value,
            order.DeletedAt!.Value,
            names[order.DeletedById!.Value],
            order.DeletedAt!.Value + Order.TrashRetention))];
    }

    private static IQueryable<Order> Sorted(IQueryable<Order> orders, string tab) => tab switch
    {
        // Đang chờ: chờ lâu nhất trước; hai tab còn lại: mới nhất trước (M08)
        OrderListTabs.Drafts => orders.OrderBy(order => order.CreatedAt).ThenBy(order => order.Id),
        OrderListTabs.Cancelled => orders.OrderByDescending(order => order.CancelledAt).ThenByDescending(order => order.Id),
        _ => orders.OrderByDescending(order => order.CompletedAt).ThenByDescending(order => order.Id),
    };

    private IQueryable<Order> Filtered(OrderListFilter filter, DateOnly? cashierToday)
    {
        var start = VietnamClock.StartOf(filter.From);
        var end = VietnamClock.StartOf(filter.To.AddDays(1));
        var orders = dbContext.Set<Order>().AsNoTracking().Where(order => order.BusinessLine == BusinessLine.CarWash);
        orders = filter.Tab switch
        {
            // Hoá đơn lọc theo lúc hoàn tất; Đang chờ không lọc ngày; Đã huỷ lọc theo lúc huỷ (M08)
            OrderListTabs.Drafts => orders.Where(order => order.Status == OrderStatus.Draft),
            OrderListTabs.Cancelled => orders.Where(order =>
                order.Status == OrderStatus.Cancelled && order.CancelledAt >= start && order.CancelledAt < end),
            _ => orders.Where(order => order.Status == OrderStatus.Completed && order.CompletedAt >= start && order.CompletedAt < end),
        };

        if (cashierToday is { } today && filter.Tab == OrderListTabs.Cancelled)
        {
            // Bảng 2.2: thu ngân chỉ thấy hoá đơn bán và huỷ trong hôm nay, và đơn lưu tạm huỷ hôm nay.
            // Cùng quy tắc với OrderVisibility (mở đơn theo id): sửa ở đây thì sửa cả ở đó
            var todayStart = VietnamClock.StartOf(today);
            orders = orders.Where(order => order.CompletedAt == null || order.CompletedAt >= todayStart);
        }

        if (filter.PaymentMethodId is { } methodId)
        {
            orders = orders.Where(order => dbContext.Set<Payment>().Any(payment => payment.OrderId == order.Id && payment.PaymentMethodId == methodId));
        }

        if (filter.IsOwingOnly)
        {
            orders = orders.Where(order => InvoiceDebts.All(dbContext, BusinessLine.CarWash).Any(debt => debt.OrderId == order.Id));
        }

        return Searched(orders, filter.Search);
    }

    // M08: tìm theo mã, biển số, tên, số điện thoại trong khoảng thời gian đang chọn; tên không dấu như M03
    private static IQueryable<Order> Searched(IQueryable<Order> orders, string? search)
    {
        var text = NameRules.Normalize(search);
        if (text.Length == 0)
        {
            return orders;
        }

        var upper = text.ToUpperInvariant();
        var unaccented = DiacriticsRemover.ToUnaccentedLowercase(text);
        return orders.Where(order =>
            order.OrderCode.Contains(upper)
            || (order.InvoiceCode != null && order.InvoiceCode.Contains(upper))
            || (order.LicensePlate != null && order.LicensePlate.Contains(upper))
            || (order.CustomerUnaccentedName != null && order.CustomerUnaccentedName.Contains(unaccented))
            || (order.CustomerPhone != null && order.CustomerPhone.Contains(text)));
    }

    private static string? NameOf(Dictionary<long, string> names, long? userId) => userId is { } id ? names[id] : null;
}
