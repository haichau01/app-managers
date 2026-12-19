using CarWash.Application.Abstractions;
using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Dựng nội dung đơn từ dữ liệu app gửi, dùng chung cho Lưu tạm và thanh toán: khoá và nạp hàng hoá (bậc 6), lấy giá theo
/// 6.1 quy tắc 11, kiểm tra số lượng và ghi chú.
/// </summary>
public sealed class DraftContentBuilder(ICarWashRowLocks carWashLocks, SoldProducts soldProducts)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    /// <param name="existing">Đơn lưu tạm đã có trên máy chủ, đã khoá; trống nếu đơn mới.</param>
    public async Task<DraftContent> BuildAsync(OrderInput input, Order? existing, CancellationToken transactionToken)
    {
        var (content, _) = await BuildCoreAsync(input, existing, UnitPriceOf, transactionToken);
        return content;
    }

    /// <summary>
    /// Đơn bán khi mất mạng: giá theo bản đã lưu trên máy lúc bán (mục 4.10, quy tắc 4). Giá khác giá hiện tại vẫn nhận;
    /// trả về các dòng đó để ghi nhật ký.
    /// </summary>
    public Task<(DraftContent Content, IReadOnlyList<PriceDifference> Differences)> BuildAtSalePricesAsync(
        OrderInput input,
        Order? existing,
        CancellationToken transactionToken) =>
        BuildCoreAsync(input, existing, SalePriceOf, transactionToken);

    /// <summary>
    /// Số phải trả máy chủ tính cho đơn ngoại tuyến như một đơn riêng, theo giá trên máy lúc bán (mục 4.10, quy tắc 4, 8, 9):
    /// không dựa vào đơn lưu tạm gốc hay dòng đã lưu của nó.
    /// </summary>
    public async Task<OrderPrice> PriceAtSalePricesAsync(OrderInput input, CancellationToken transactionToken)
    {
        var separate = input with { ExpectedVersion = null, Lines = [.. input.Lines.Select(line => line with { LineId = null })] };
        var (content, _) = await BuildAtSalePricesAsync(separate, null, transactionToken);
        return OrderPricing.Calculate(
            [.. content.Lines.Select(line => new LinePriceInput(line.Quantity, line.UnitPrice, line.Discount))],
            content.OrderDiscount);
    }

    private async Task<(DraftContent Content, IReadOnlyList<PriceDifference> Differences)> BuildCoreAsync(
        OrderInput input,
        Order? existing,
        Func<DraftLineInput, Product, Dictionary<long, OrderLine>, long> unitPriceOf,
        CancellationToken transactionToken)
    {
        var productIds = input.Lines.Select(line => line.ProductId).Distinct().ToList();
        await carWashLocks.LockProductsAsync(productIds, transactionToken);
        var products = await soldProducts.LoadAsync(CurrentBusinessLine, productIds, transactionToken);

        var storedLines = existing?.Lines.ToDictionary(line => line.Id) ?? [];
        var lines = input.Lines
            .Select(line =>
            {
                var (product, snapshot) = products[line.ProductId];
                var unitPrice = unitPriceOf(line, product, storedLines);
                return DraftLine.Create(snapshot, product.AllowsFractionalQuantity, line.Quantity, unitPrice, DiscountOf(line), line.Note);
            })
            .ToList();
        var differences = input.Lines
            .Select(line => (line, products[line.ProductId].Product))
            .Where(pair => !pair.Product.RequiresPriceAtSale && pair.line.UnitPrice != pair.Product.SalePrice)
            .Select(pair => new PriceDifference(pair.Product.Id, pair.line.UnitPrice, pair.Product.SalePrice))
            .ToList();
        var content = new DraftContent(OrderContact.Create(input.LicensePlate, input.CustomerName, input.CustomerPhone), OrderDiscountOf(input), lines);
        return (content, differences);
    }

    // Mục 4.10, quy tắc 4: máy chủ vẫn kiểm tra đơn giá trong khoảng cho phép (5.2); chỉ hàng nhập giá khi bán mới cấm giá 0đ
    private static long SalePriceOf(DraftLineInput line, Product product, Dictionary<long, OrderLine> storedLines)
    {
        var minUnitPrice = product.RequiresPriceAtSale ? 1 : 0;
        if (line.UnitPrice < minUnitPrice || line.UnitPrice > ProductPricing.MaxSalePrice)
        {
            throw SalesErrors.InvalidUnitPrice();
        }

        return line.UnitPrice;
    }

    /// <summary>
    /// Hàng hoá nhập giá khi bán dùng giá người bán nhập, kể cả khi sửa dòng đã lưu (6.1 quy tắc 1, M05). Hàng hoá khác theo
    /// 6.1 quy tắc 11: giá lấy lúc thêm vào đơn. Dòng đã lưu giữ đơn giá đã lưu. Dòng mới lấy giá hiện tại; app đang hiện giá
    /// khác thì từ chối để người bán thấy giá mới trước khi lưu.
    /// </summary>
    private static long UnitPriceOf(DraftLineInput line, Product product, Dictionary<long, OrderLine> storedLines)
    {
        if (product.RequiresPriceAtSale)
        {
            // M05: đơn giá bắt buộc, lớn hơn 0, trong khoảng giá bán cho phép (5.2)
            if (line.UnitPrice <= 0 || line.UnitPrice > ProductPricing.MaxSalePrice)
            {
                throw SalesErrors.InvalidUnitPrice();
            }

            return line.UnitPrice;
        }

        if (line.LineId is { } lineId && storedLines.TryGetValue(lineId, out var stored) && stored.ProductId == line.ProductId)
        {
            return stored.UnitPrice;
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

    private static OrderDiscount? OrderDiscountOf(OrderInput input) => input.OrderDiscountType switch
    {
        null => null,
        DiscountTypes.Amount => OrderDiscount.ByAmount(input.OrderDiscountAmount ?? 0),
        DiscountTypes.Percent => OrderDiscount.ByPercent(input.OrderDiscountPercent ?? 0),
        _ => throw new ArgumentOutOfRangeException(nameof(input), input.OrderDiscountType, "Api phải kiểm tra kiểu giảm trước."),
    };
}

/// <summary>Dòng của đơn ngoại tuyến bán với giá khác giá hiện tại (mục 4.10, quy tắc 4).</summary>
public sealed record PriceDifference(long ProductId, long SoldPrice, long CurrentPrice);
