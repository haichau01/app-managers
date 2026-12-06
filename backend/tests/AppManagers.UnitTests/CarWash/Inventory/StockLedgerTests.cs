using AppManagers.Shared.Common;
using CarWash.Domain.Catalog;
using CarWash.Domain.Inventory;

namespace AppManagers.UnitTests.CarWash.Inventory;

/// <summary>Tồn và giá vốn theo mục 6.6, ví dụ Nhớt (lít) ở cuối mục.</summary>
public sealed class StockLedgerTests
{
    private const long DocumentId = 7;
    private const long OrderId = 9;

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 3, 0, 0, TimeSpan.Zero);

    // Ví dụ 6.6 (NT18 phần tồn, giá vốn): tồn ban đầu, nhập, bán đơn mẫu, huỷ đơn mẫu
    [Fact]
    public void OilExampleGivesTheStockAndCostOfSection66()
    {
        var oil = TrackedOil();

        StockLedger.Open(oil, 10, 200_000, DocumentId, Now);
        Assert.Equal((10m, 200_000m), (oil.StockQuantity, oil.CostPrice));

        StockLedger.Purchase(oil, 20, 215_000, DocumentId, Now);
        Assert.Equal((30m, 210_000m), (oil.StockQuantity, oil.CostPrice));

        var sale = StockLedger.Sell(oil, 5.5m, OrderId, Now);
        Assert.Equal((24.5m, 210_000m), (oil.StockQuantity, oil.CostPrice));
        Assert.Equal(1_155_000, MoneyRounding.ToWholeDong(-sale.Quantity * sale.UnitCostPrice));

        StockLedger.CancelSale(oil, -sale.Quantity, sale.UnitCostPrice, OrderId, Now);
        Assert.Equal((30m, 210_000m), (oil.StockQuantity, oil.CostPrice));
    }

    // Quy tắc 8 (N29): bật theo dõi, bán 2 lít (tồn −2), đếm còn 10 lít giá 200.000đ: biến động +12
    [Fact]
    public void OpeningStockIsTheCountedQuantityEvenAfterSellingFirst()
    {
        var oil = TrackedOil();
        StockLedger.Sell(oil, 2, OrderId, Now);

        var opening = StockLedger.Open(oil, 10, 200_000, DocumentId, Now);

        Assert.Equal(12m, opening.Quantity);
        Assert.Equal((10m, 200_000m), (oil.StockQuantity, oil.CostPrice));
    }

    // Quy tắc 5: thiếu tồn vẫn bán, tồn âm, giá vốn phần bán âm là giá vốn hiện có
    [Fact]
    public void SellingMoreThanInStockLeavesNegativeStockAtTheCurrentCost()
    {
        var oil = Opened(3, 200_000);

        var sale = StockLedger.Sell(oil, 5, OrderId, Now);

        Assert.Equal((-2m, 200_000m), (oil.StockQuantity, sale.UnitCostPrice));
    }

    // Quy tắc 1: tồn cũ âm thì giá vốn mới bằng giá nhập
    [Fact]
    public void PurchaseIntoNegativeStockTakesThePurchasePrice()
    {
        var oil = Opened(3, 200_000);
        StockLedger.Sell(oil, 5, OrderId, Now);

        StockLedger.Purchase(oil, 10, 230_000, DocumentId, Now);

        Assert.Equal((8m, 230_000m), (oil.StockQuantity, oil.CostPrice));
    }

    // Quy tắc 1: giữ 4 số lẻ, 300.001 ÷ 3
    [Fact]
    public void AverageCostKeepsFourDecimals()
    {
        var oil = Opened(2, 100_000);

        StockLedger.Purchase(oil, 1, 100_001, DocumentId, Now);

        Assert.Equal(100_000.3333m, oil.CostPrice);
    }

    // Quy tắc 6: chênh lệch = thực tế − sổ, giá vốn giữ nguyên
    [Fact]
    public void StocktakeRecordsTheDifferenceWithoutChangingCost()
    {
        var oil = Opened(30, 210_000);

        var stocktake = StockLedger.Stocktake(oil, 28, DocumentId, Now);

        Assert.Equal(-2m, stocktake.Quantity);
        Assert.Equal((28m, 210_000m), (oil.StockQuantity, oil.CostPrice));
    }

    // Quy tắc 7: huỷ phiếu nhập 20 lít giá 215.000đ ở ví dụ 6.6: (6.300.000 − 4.300.000) ÷ 10
    [Fact]
    public void CancellingAPurchaseRemovesItFromTheAverage()
    {
        var oil = Opened(10, 200_000);
        StockLedger.Purchase(oil, 20, 215_000, DocumentId, Now);

        StockLedger.CancelPurchase(oil, 20, 215_000, DocumentId, Now);

        Assert.Equal((10m, 200_000m), (oil.StockQuantity, oil.CostPrice));
    }

    // Quy tắc 7: tồn còn lại không dương thì giữ giá vốn hiện tại
    [Fact]
    public void CancellingAPurchaseKeepsTheCostWhenNoStockRemains()
    {
        var oil = Opened(10, 200_000);
        StockLedger.Purchase(oil, 20, 215_000, DocumentId, Now);
        StockLedger.Sell(oil, 25, OrderId, Now);

        StockLedger.CancelPurchase(oil, 20, 215_000, DocumentId, Now);

        Assert.Equal((-15m, 210_000m), (oil.StockQuantity, oil.CostPrice));
    }

    // Quy tắc 7: kết quả âm thì giữ giá vốn hiện tại
    [Fact]
    public void CancellingAPurchaseKeepsTheCostWhenTheAverageWouldBeNegative()
    {
        var oil = Opened(10, 1_000);
        StockLedger.Purchase(oil, 10, 100_000, DocumentId, Now);
        StockLedger.Stocktake(oil, 15, DocumentId, Now);

        StockLedger.CancelPurchase(oil, 10, 100_000, DocumentId, Now);

        Assert.Equal((5m, 50_500m), (oil.StockQuantity, oil.CostPrice));
    }

    // Quy tắc 4: hàng chưa hoặc đã tắt theo dõi thì không đổi kho; nơi gọi phải bỏ qua (NT26)
    [Fact]
    public void UntrackedProductCannotChangeStock()
    {
        var oil = Product.Create("SP000001", OilDetails(), ProductStatus.OnSale, Now);

        Assert.Throws<InvalidOperationException>(() => StockLedger.Sell(oil, 2, OrderId, Now));
        Assert.Equal(0m, oil.StockQuantity);
    }

    private static Product TrackedOil()
    {
        var oil = Product.Create("SP000001", OilDetails(), ProductStatus.OnSale, Now);
        oil.StartStockTracking(Now);
        return oil;
    }

    private static Product Opened(decimal quantity, long unitPrice)
    {
        var oil = TrackedOil();
        StockLedger.Open(oil, quantity, unitPrice, DocumentId, Now);
        return oil;
    }

    private static ProductDetails OilDetails() =>
        ProductDetails.Create(1, "Nhớt", 300_000, null, "lít", allowsFractionalQuantity: true, requiresPriceAtSale: false, costPrice: 0);
}
