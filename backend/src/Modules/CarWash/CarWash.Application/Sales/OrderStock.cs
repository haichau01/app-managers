using CarWash.Application.Abstractions;
using CarWash.Application.Catalog;
using CarWash.Application.Inventory;
using CarWash.Domain.Inventory;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Kho đi theo hoá đơn (F44, mục 6.6): hoàn tất thì trừ, huỷ thì cộng lại đúng phần chính hoá đơn đó đã trừ.</summary>
public sealed class OrderStock(ICarWashRowLocks carWashLocks, IProductRepository products, IStockMovementRepository movements)
{
    /// <summary>Gọi sau khi đã khoá hàng hoá của các dòng và đã lưu hoá đơn để có id. Hàng không theo dõi kho thì bỏ qua.</summary>
    public async Task TakeOutAsync(Order invoice, CancellationToken transactionToken)
    {
        var productsById = await LoadAsync(invoice.Lines.Select(line => line.ProductId), transactionToken);
        foreach (var line in invoice.Lines.Where(line => productsById[line.ProductId].IsStockTracked))
        {
            movements.Add(StockLedger.Sell(productsById[line.ProductId], line.Quantity, invoice.Id, StockTimeOf(invoice)));
        }
    }

    /// <summary>
    /// Quy tắc 4: chỉ cộng lại biến động bán của hoá đơn này; dòng bán lúc chưa theo dõi kho không có biến động nên không đổi kho
    /// (NT26). Hàng đang tắt theo dõi, hoặc bán từ lần theo dõi trước, thì không cộng. Khoá hàng hoá ở đây (bậc 6, sau khi đã khoá đơn).
    /// </summary>
    public async Task PutBackAsync(long orderId, DateTimeOffset now, CancellationToken transactionToken)
    {
        var sales = await movements.ListSalesOfOrderAsync(orderId, transactionToken);
        var productIds = sales.Select(sale => sale.ProductId).Distinct().ToList();
        await carWashLocks.LockProductsAsync(productIds, transactionToken);
        var productsById = await LoadAsync(productIds, transactionToken);
        foreach (var sale in sales.Where(sale => productsById[sale.ProductId].TracksStockSince(sale.CreatedAt)))
        {
            movements.Add(StockLedger.CancelSale(productsById[sale.ProductId], -sale.Quantity, sale.UnitCostPrice, orderId, now));
        }
    }

    // Mục 4.10 quy tắc 3: đơn ngoại tuyến trừ kho lúc đồng bộ, không theo giờ bán; huỷ so giờ này với lúc bật theo dõi kho
    private static DateTimeOffset StockTimeOf(Order invoice) => invoice.SyncedAt ?? invoice.CompletedAt!.Value;

    private async Task<Dictionary<long, Domain.Catalog.Product>> LoadAsync(IEnumerable<long> productIds, CancellationToken transactionToken) =>
        (await products.ListForChangeAsync([.. productIds.Distinct()], transactionToken)).ToDictionary(product => product.Id);
}
