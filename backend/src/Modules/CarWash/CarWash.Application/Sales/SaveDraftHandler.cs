using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Lưu tạm và lưu tạm lại (F14; mục 4.3, N32). Cùng mã chống trùng: nội dung giống hệt là gửi lại, coi như thành công;
/// khác nội dung là một lần sửa, đúng phiên bản thì lưu, sai thì từ chối. Đơn đã hoàn tất hoặc đã huỷ thì từ chối.
/// </summary>
public sealed class SaveDraftHandler(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    ICarWashRowLocks carWashLocks,
    IOrderRepository orders,
    SoldProducts soldProducts,
    ICodeGenerator codeGenerator,
    TimeProvider timeProvider)
{
    /// <summary>Loại mã chống trùng của đơn, dùng chung cho Lưu tạm và thanh toán (bậc 1, mục 5 thiết kế source base).</summary>
    public const string OrderIdempotencyScope = "car-wash.order";

    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    /// <returns>Id của đơn đã lưu.</returns>
    public Task<long> HandleAsync(SaveDraftCommand command, SalesActor actor, CancellationToken cancellationToken)
    {
        RequireValidClientOrderId(command.ClientOrderId);
        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await rowLocks.LockIdempotencyKeyAsync(OrderIdempotencyScope, command.ClientOrderId, transactionToken);
                var order = await LockExistingOrderAsync(command.ClientOrderId, transactionToken);
                if (order is not null && order.Status != OrderStatus.Draft)
                {
                    throw SalesErrors.OrderNotDraft(OrderStatuses.From(order.Status));
                }

                var productIds = command.Lines.Select(line => line.ProductId).Distinct().ToList();
                await carWashLocks.LockProductsAsync(productIds, transactionToken);
                var products = await soldProducts.LoadAsync(CurrentBusinessLine, productIds, transactionToken);
                var content = ToContent(command, products, order);
                var now = timeProvider.GetUtcNow();

                if (order is null)
                {
                    return await CreateAsync(command, content, actor, now, transactionToken);
                }

                // N32: gửi lại đúng nội dung đã lưu thì coi là thành công, không tăng phiên bản
                if (order.HasSameContent(content))
                {
                    return order.Id;
                }

                if (command.ExpectedVersion != order.Version)
                {
                    throw SalesErrors.OrderVersionConflict();
                }

                orders.RemoveLines(order.ReplaceDraft(content, now));
                return order.Id;
            },
            cancellationToken);
    }

    // Mã chống trùng do app sinh (4.3); dạng UUID để hai máy không trùng nhau
    private static void RequireValidClientOrderId(string clientOrderId)
    {
        if (!Guid.TryParseExact(clientOrderId, "D", out _))
        {
            throw SalesErrors.InvalidClientOrderId();
        }
    }

    private static DraftContent ToContent(
        SaveDraftCommand command,
        IReadOnlyDictionary<long, (Product Product, SoldProduct Snapshot)> products,
        Order? existing)
    {
        var storedLines = existing?.Lines.ToDictionary(line => line.Id) ?? [];
        var lines = command.Lines
            .Select(line =>
            {
                var (product, snapshot) = products[line.ProductId];
                var unitPrice = UnitPriceOf(line, product, storedLines);
                return DraftLine.Create(snapshot, product.AllowsFractionalQuantity, line.Quantity, unitPrice, DiscountOf(line), line.Note);
            })
            .ToList();
        return new DraftContent(
            OrderContact.Create(command.LicensePlate, command.CustomerName, command.CustomerPhone),
            OrderDiscountOf(command),
            lines);
    }

    /// <summary>
    /// 6.1 quy tắc 11: giá lấy lúc thêm vào đơn. Dòng đã lưu giữ đơn giá đã lưu. Dòng mới lấy giá hiện tại; app đang hiện giá
    /// khác thì từ chối để người bán thấy giá mới trước khi lưu. Sản phẩm nhập giá khi bán dùng giá người bán nhập.
    /// </summary>
    private static long UnitPriceOf(DraftLineInput line, Product product, Dictionary<long, OrderLine> storedLines)
    {
        if (line.LineId is { } lineId && storedLines.TryGetValue(lineId, out var stored) && stored.ProductId == line.ProductId)
        {
            return stored.UnitPrice;
        }

        if (product.RequiresPriceAtSale)
        {
            // M05: đơn giá bắt buộc, lớn hơn 0, trong khoảng giá bán cho phép (5.2)
            if (line.UnitPrice <= 0 || line.UnitPrice > ProductPricing.MaxSalePrice)
            {
                throw SalesErrors.InvalidUnitPrice();
            }

            return line.UnitPrice;
        }

        if (line.UnitPrice != product.SalePrice)
        {
            throw SalesErrors.PriceChanged(product.Id);
        }

        return product.SalePrice;
    }

    private static LineDiscount? DiscountOf(DraftLineInput line) => line.DiscountType switch
    {
        null => null,
        LineDiscountTypes.Amount => LineDiscount.ByAmount(line.DiscountAmount ?? 0),
        LineDiscountTypes.Percent => LineDiscount.ByPercent(line.DiscountPercent ?? 0),
        LineDiscountTypes.NewPrice => LineDiscount.ByNewPrice(line.NewPrice ?? 0),
        _ => throw new ArgumentOutOfRangeException(nameof(line), line.DiscountType, "Api phải kiểm tra kiểu giảm trước."),
    };

    private static OrderDiscount? OrderDiscountOf(SaveDraftCommand command) => command.OrderDiscountType switch
    {
        null => null,
        DiscountTypes.Amount => OrderDiscount.ByAmount(command.OrderDiscountAmount ?? 0),
        DiscountTypes.Percent => OrderDiscount.ByPercent(command.OrderDiscountPercent ?? 0),
        _ => throw new ArgumentOutOfRangeException(nameof(command), command.OrderDiscountType, "Api phải kiểm tra kiểu giảm trước."),
    };

    private async Task<Order?> LockExistingOrderAsync(string clientOrderId, CancellationToken transactionToken)
    {
        if (await orders.FindIdByClientOrderIdAsync(clientOrderId, transactionToken) is not { } orderId)
        {
            return null;
        }

        // Bậc 3: khoá đơn trước khách và sản phẩm
        await carWashLocks.LockOrderAsync(orderId, transactionToken);
        return await orders.FindForChangeAsync(orderId, transactionToken);
    }

    private async Task<long> CreateAsync(
        SaveDraftCommand command,
        DraftContent content,
        SalesActor actor,
        DateTimeOffset now,
        CancellationToken transactionToken)
    {
        // App chưa từng lưu mà gửi phiên bản là lỗi phía app: không có đơn để sửa
        if (command.ExpectedVersion is not null)
        {
            throw SalesErrors.OrderVersionConflict();
        }

        // Bậc 8: cấp mã sau mọi khoá khác
        var codes = await codeGenerator.IssueAsync([Order.OrderCodePrefix], transactionToken);
        var order = Order.CreateDraft(codes[0], command.ClientOrderId, content, actor.UserId, now);
        orders.Add(order);
        await unitOfWork.SaveChangesAsync(transactionToken);
        return order.Id;
    }
}
