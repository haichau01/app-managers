using System.Globalization;
using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Phiếu nhập hàng, kiểm kho, tồn ban đầu (F45, F46, M24; mục 6.6) qua HTTP với PostgreSQL thật. Mỗi test dùng hàng hoá và
/// tài khoản riêng do <see cref="SalesTestClient.SetupAsync"/> tạo.
/// </summary>
public sealed class StockDocumentEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string ProductsPath = "/api/car-wash/products";
    private const string StockDocumentsPath = "/api/car-wash/stock-documents";

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public StockDocumentEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static DateOnly Today => VietnamClock.DateOf(DateTimeOffset.UtcNow);

    // NT18 phần tồn, giá vốn (ví dụ 6.6); F45: nhập hàng trả từ quỹ tạo phiếu chi
    [Fact]
    public async Task OilExampleGivesStockAndCostAndPaysThePurchaseFromTheFund()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);

        await CreateAsync(owner, Opening(setup.OilId, "10", 200_000, book: "0"));
        await CreateAsync(owner, Purchase(setup.OilId, "20", 215_000, setup.AccountId));
        var afterPurchase = await StockAsync(owner, setup.OilId);
        var invoiceId = (await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)])))
            .GetProperty("id").GetInt64();
        var afterSale = await StockAsync(owner, setup.OilId);
        await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoiceId}/cancel-invoice", new { reason = "Nhập sai giá" });
        var afterCancel = await StockAsync(owner, setup.OilId);

        Assert.Equal((30m, 210_000m), afterPurchase);
        Assert.Equal((24.5m, 210_000m), afterSale);
        Assert.Equal((30m, 210_000m), afterCancel);
        var voucher = (await PurchaseVouchersAsync(owner, setup.AccountId)).Single();
        Assert.Equal(4_300_000, voucher.GetProperty("amount").GetInt64());
    }

    // NT26: bán 2 lít khi chưa theo dõi, bật theo dõi, nhập tồn ban đầu 10 lít, huỷ hoá đơn cũ: tồn vẫn 10 lít
    [Fact]
    public async Task CancellingASaleMadeBeforeTrackingKeepsTheOpeningStock()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var invoiceId = await SellOilAsync(owner, setup, "2");
        await StartTrackingAsync(owner, setup.OilId);
        await CreateAsync(owner, Opening(setup.OilId, "10", 200_000, book: "0"));

        await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoiceId}/cancel-invoice", new { reason = "Nhập sai giá" });

        Assert.Equal((10m, 200_000m), await StockAsync(owner, setup.OilId));
    }

    // 6.6 quy tắc 4 (1.24): tồn 10, bán 2, kiểm kho về 0, tắt, bật, tồn ban đầu 5, huỷ hoá đơn cũ: tồn vẫn 5
    [Fact]
    public async Task CancellingASaleFromAnEarlierTrackingPeriodKeepsTheNewOpeningStock()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        await CreateAsync(owner, Opening(setup.OilId, "10", 200_000, book: "0"));
        var invoiceId = await SellOilAsync(owner, setup, "2");
        await CreateAsync(owner, Stocktake(setup.OilId, "0", book: "8"));
        await StopTrackingAsync(owner, setup.OilId);
        await StartTrackingAsync(owner, setup.OilId);
        await CreateAsync(owner, Opening(setup.OilId, "5", 220_000, book: "0"));

        await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoiceId}/cancel-invoice", new { reason = "Nhập sai giá" });

        Assert.Equal((5m, 220_000m), await StockAsync(owner, setup.OilId));
    }

    // 6.6 quy tắc 7 (1.24): huỷ phiếu nhập của lần theo dõi trước không trừ vào tồn mới, vẫn huỷ phiếu chi đi kèm
    [Fact]
    public async Task CancellingAPurchaseFromAnEarlierTrackingPeriodKeepsTheNewOpeningStock()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        var purchase = await CreateAsync(owner, Purchase(setup.OilId, "5", 200_000, setup.AccountId));
        await CreateAsync(owner, Stocktake(setup.OilId, "0", book: "5"));
        await StopTrackingAsync(owner, setup.OilId);
        await StartTrackingAsync(owner, setup.OilId);
        await CreateAsync(owner, Opening(setup.OilId, "5", 220_000, book: "0"));

        await CancelAsync(owner, purchase);

        Assert.Equal((5m, 220_000m), await StockAsync(owner, setup.OilId));
        Assert.Equal("CANCELLED", (await PurchaseVouchersAsync(owner, setup.AccountId)).Single().GetProperty("status").GetString());
    }

    // 6.6 quy tắc 7 (1.24): hàng đang tắt theo dõi thì huỷ phiếu nhập không đổi kho, vẫn huỷ phiếu chi đi kèm
    [Fact]
    public async Task CancellingAPurchaseWhileTrackingIsOffLeavesStockAndCancelsTheVoucher()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        var purchase = await CreateAsync(owner, Purchase(setup.OilId, "5", 200_000, setup.AccountId));
        await CreateAsync(owner, Stocktake(setup.OilId, "0", book: "5"));
        await StopTrackingAsync(owner, setup.OilId);

        await CancelAsync(owner, purchase);

        Assert.Equal(0m, (await StockAsync(owner, setup.OilId)).Stock);
        Assert.Equal("CANCELLED", (await PurchaseVouchersAsync(owner, setup.AccountId)).Single().GetProperty("status").GetString());
    }

    // 6.6 quy tắc 8 (N29): bật theo dõi, bán 2 lít (tồn −2), đếm còn 10 lít: tồn 10. Chỉ một lần mỗi lần bật theo dõi
    [Fact]
    public async Task OpeningStockIsTheCountAfterSellingFirstAndOnlyOnce()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        await SellOilAsync(owner, setup, "2");

        await CreateAsync(owner, Opening(setup.OilId, "10", 200_000, book: "-2"));
        var second = await owner.SendAsync(HttpMethod.Post, StockDocumentsPath, Opening(setup.OilId, "12", 200_000, book: "10"));

        Assert.Equal((10m, 200_000m), await StockAsync(owner, setup.OilId));
        Assert.Equal("OPENING_STOCK_NOT_ALLOWED", await ApiTestClient.ReadErrorCodeAsync(second));
    }

    // 6.6 quy tắc 8: đã có phiếu nhập còn hiệu lực từ lúc bật thì không nhập tồn ban đầu; huỷ phiếu nhập thì nhập được
    [Fact]
    public async Task OpeningStockIsRefusedAfterAnActivePurchase()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        var purchase = await CreateAsync(owner, Purchase(setup.OilId, "5", 200_000, fundId: null));

        var whileActive = await owner.SendAsync(HttpMethod.Post, StockDocumentsPath, Opening(setup.OilId, "10", 200_000, book: "5"));
        await CancelAsync(owner, purchase);
        var afterCancel = await owner.SendAsync(HttpMethod.Post, StockDocumentsPath, Opening(setup.OilId, "10", 200_000, book: "0"));

        Assert.Equal("OPENING_STOCK_NOT_ALLOWED", await ApiTestClient.ReadErrorCodeAsync(whileActive));
        Assert.Equal(HttpStatusCode.OK, afterCancel.StatusCode);
    }

    // F46: đếm 24 lít, sổ 24,5 lít: chênh lệch −0,5, giá vốn giữ nguyên. M24: tồn đổi trong lúc kiểm thì báo tồn mới
    [Fact]
    public async Task StocktakeRecordsTheDifferenceAndRefusesAStaleBookQuantity()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        await CreateAsync(owner, Opening(setup.OilId, "24.5", 210_000, book: "0"));

        var stale = await owner.SendAsync(HttpMethod.Post, StockDocumentsPath, Stocktake(setup.OilId, "24", book: "30"));
        await CreateAsync(owner, Stocktake(setup.OilId, "24", book: "24.5"));

        Assert.Equal("STOCK_CHANGED", await ApiTestClient.ReadErrorCodeAsync(stale));
        Assert.Equal((24m, 210_000m), await StockAsync(owner, setup.OilId));
    }

    // 6.6 quy tắc 7: huỷ phiếu nhập trừ lại kho, bỏ khỏi giá vốn, huỷ phiếu chi đi kèm; chỉ huỷ được phiếu nhập, một lần
    [Fact]
    public async Task CancellingAPurchaseRevertsStockCostAndItsVoucher()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        var opening = await CreateAsync(owner, Opening(setup.OilId, "10", 200_000, book: "0"));
        var purchase = await CreateAsync(owner, Purchase(setup.OilId, "20", 215_000, setup.AccountId));

        await CancelAsync(owner, purchase);
        var twice = await owner.SendAsync(HttpMethod.Post, $"{StockDocumentsPath}/{purchase}/cancel", new { reason = "Nhập nhầm" });
        var notPurchase = await owner.SendAsync(HttpMethod.Post, $"{StockDocumentsPath}/{opening}/cancel", new { reason = "Nhập nhầm" });

        Assert.Equal((10m, 200_000m), await StockAsync(owner, setup.OilId));
        Assert.Equal("CANCELLED", (await PurchaseVouchersAsync(owner, setup.AccountId)).Single().GetProperty("status").GetString());
        Assert.Equal("STOCK_DOCUMENT_ALREADY_CANCELLED", await ApiTestClient.ReadErrorCodeAsync(twice));
        Assert.Equal("STOCK_DOCUMENT_NOT_PURCHASE", await ApiTestClient.ReadErrorCodeAsync(notPurchase));
    }

    // NT19: bấm Lưu phiếu kho nhiều lần cùng lúc chỉ ghi một lần; gửi lại cùng mã mà sửa số lượng thì bị từ chối
    [Fact]
    public async Task SavingTheSameDocumentManyTimesRecordsItOnce()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            owner.SendAsync(HttpMethod.Post, StockDocumentsPath, Purchase(setup.OilId, "20", 215_000, setup.AccountId, key))));
        var changed = await owner.SendAsync(HttpMethod.Post, StockDocumentsPath, Purchase(setup.OilId, "21", 215_000, setup.AccountId, key));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Single(await Task.WhenAll(responses.Select(ReadIdAsync)).ContinueWith(ids => ids.Result.Distinct()));
        Assert.Equal((20m, 215_000m), await StockAsync(owner, setup.OilId));
        Assert.Single(await PurchaseVouchersAsync(owner, setup.AccountId));
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", await ApiTestClient.ReadErrorCodeAsync(changed));
    }

    // Phiếu kho chỉ cho hàng đang theo dõi tồn kho
    [Fact]
    public async Task ProductNotTrackedIsRefused()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);

        var response = await owner.SendAsync(HttpMethod.Post, StockDocumentsPath, Purchase(setup.OilId, "20", 215_000, fundId: null));

        Assert.Equal("STOCK_NOT_TRACKED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // F06: hàng đã có phiếu kho thì không xoá, để giữ lịch sử nhập xuất
    [Fact]
    public async Task ProductWithStockHistoryCannotBeDeleted()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        await CreateAsync(owner, Opening(setup.OilId, "10", 200_000, book: "0"));

        var response = await owner.SendAsync(HttpMethod.Delete, $"{ProductsPath}/{setup.OilId}");

        Assert.Equal("PRODUCT_HAS_SALES", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // M23: giá trị tồn = làm tròn(tồn × giá vốn), âm khi tồn âm. F44: lịch sử nhập xuất mới nhất trước, kèm mã hoá đơn, mã phiếu
    [Fact]
    public async Task StockListShowsValueAndHistoryShowsEachMovement()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        await CreateAsync(owner, Opening(setup.OilId, "10", 200_000, book: "0"));
        await SellOilAsync(owner, setup, "12");

        var oilCode = (await owner.GetJsonAsync($"{ProductsPath}/{setup.OilId}")).GetProperty("code").GetString();

        var all = await owner.GetJsonAsync("/api/car-wash/stock");
        var filtered = await owner.GetJsonAsync($"/api/car-wash/stock?search={oilCode}&categoryId={setup.CategoryId}&filter=OUT_OF_STOCK&page=1");
        var notFound = await owner.GetJsonAsync($"/api/car-wash/stock?search={oilCode}&categoryId={setup.CategoryId}&filter=ALL&page=2");
        var badFilter = await owner.SendAsync(HttpMethod.Get, "/api/car-wash/stock?filter=EMPTY");
        var history = await owner.GetJsonAsync($"/api/car-wash/stock/{setup.OilId}/movements");
        var unknown = await owner.SendAsync(HttpMethod.Get, "/api/car-wash/stock/999999999/movements");

        var oil = filtered.GetProperty("items").EnumerateArray().Single();
        Assert.Equal(setup.OilId, oil.GetProperty("productId").GetInt64());
        Assert.Equal(-2m, Decimal(oil, "stockQuantity"));
        Assert.Equal(-400_000, oil.GetProperty("stockValue").GetInt64());
        Assert.Equal(1, filtered.GetProperty("totalCount").GetInt32());
        Assert.Equal(all.GetProperty("totalStockValue").GetInt64(), filtered.GetProperty("totalStockValue").GetInt64());
        Assert.Empty(notFound.GetProperty("items").EnumerateArray());
        Assert.DoesNotContain(all.GetProperty("items").EnumerateArray(), item => item.GetProperty("productId").GetInt64() == setup.PackageId);
        Assert.Equal(HttpStatusCode.BadRequest, badFilter.StatusCode);
        var movements = history.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(["SALE", "OPENING"], movements.Select(movement => movement.GetProperty("kind").GetString()));
        Assert.Equal(-12m, Decimal(movements[0], "quantity"));
        Assert.StartsWith("HD", movements[0].GetProperty("invoiceCode").GetString(), StringComparison.Ordinal);
        Assert.StartsWith("TD", movements[1].GetProperty("stockDocumentCode").GetString(), StringComparison.Ordinal);
        Assert.Equal("PRODUCT_NOT_FOUND", await ApiTestClient.ReadErrorCodeAsync(unknown));
    }

    // M24: chi tiết phiếu nhập có các dòng và phiếu chi tự tạo; sau khi huỷ có lý do
    [Fact]
    public async Task StockDocumentDetailShowsLinesVoucherAndCancellation()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        var purchase = await CreateAsync(owner, Purchase(setup.OilId, "20", 215_000, setup.AccountId));
        await CancelAsync(owner, purchase);

        var detail = await owner.GetJsonAsync($"{StockDocumentsPath}/{purchase}");
        var missing = await owner.SendAsync(HttpMethod.Get, $"{StockDocumentsPath}/999999999");

        Assert.Equal("PURCHASE", detail.GetProperty("kind").GetString());
        Assert.Equal(4_300_000, detail.GetProperty("totalAmount").GetInt64());
        Assert.StartsWith("PC", detail.GetProperty("fundEntryCode").GetString(), StringComparison.Ordinal);
        Assert.Equal("CANCELLED", detail.GetProperty("status").GetString());
        Assert.Equal("Nhập nhầm", detail.GetProperty("cancelReason").GetString());
        var line = detail.GetProperty("lines").EnumerateArray().Single();
        Assert.Equal(setup.OilId, line.GetProperty("productId").GetInt64());
        Assert.Equal(4_300_000, line.GetProperty("lineAmount").GetInt64());
        Assert.Equal("STOCK_DOCUMENT_NOT_FOUND", await ApiTestClient.ReadErrorCodeAsync(missing));
    }

    // M03: thu ngân thấy số tồn của hàng theo dõi kho, không thấy giá vốn (mục 2.2)
    [Fact]
    public async Task CashierSeesStockInTheSalesCatalogWithoutCost()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        await CreateAsync(owner, Opening(setup.OilId, "10", 200_000, book: "0"));
        using var cashier = await _sales.SignInCashierAsync();

        var catalog = await cashier.GetJsonAsync("/api/car-wash/sales/catalog");

        var products = catalog.GetProperty("products").EnumerateArray().ToList();
        var oil = products.Single(product => product.GetProperty("id").GetInt64() == setup.OilId);
        var package = products.Single(product => product.GetProperty("id").GetInt64() == setup.PackageId);
        Assert.Equal(10m, Decimal(oil, "stockQuantity"));
        Assert.Equal(JsonValueKind.Null, package.GetProperty("stockQuantity").ValueKind);
        Assert.False(oil.TryGetProperty("costPrice", out _));
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static object Opening(long productId, string quantity, long unitPrice, string book) => new
    {
        idempotencyKey = Guid.NewGuid().ToString(),
        kind = "OPENING",
        lines = new[] { new { productId, quantity, unitPrice, bookQuantity = book } },
    };

    private static object Stocktake(long productId, string quantity, string book) => new
    {
        idempotencyKey = Guid.NewGuid().ToString(),
        kind = "STOCKTAKE",
        lines = new[] { new { productId, quantity, bookQuantity = book } },
    };

    private static object Purchase(long productId, string quantity, long unitPrice, long? fundId, string? key = null) => new
    {
        idempotencyKey = key ?? Guid.NewGuid().ToString(),
        kind = "PURCHASE",
        supplierName = "Cửa hàng nhớt",
        fundId,
        lines = new[] { new { productId, quantity, unitPrice } },
    };

    private static async Task<long> CreateAsync(ApiTestClient owner, object document)
    {
        var response = await owner.SendAsync(HttpMethod.Post, StockDocumentsPath, document);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await ReadIdAsync(response);
    }

    private static async Task CancelAsync(ApiTestClient owner, long documentId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, $"{StockDocumentsPath}/{documentId}/cancel", new { reason = "Nhập nhầm" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task StartTrackingAsync(ApiTestClient owner, long productId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, $"{ProductsPath}/{productId}/start-stock-tracking");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task StopTrackingAsync(ApiTestClient owner, long productId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, $"{ProductsPath}/{productId}/stop-stock-tracking");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<long> SellOilAsync(ApiTestClient owner, Setup setup, string quantity)
    {
        var amount = 280_000 * long.Parse(quantity, CultureInfo.InvariantCulture);
        var order = Draft(Guid.NewGuid().ToString(), [Line(setup.OilId, quantity, 280_000)]);
        return (await CheckoutAsync(owner, Checkout(order, amount, [Cash(setup, amount)]))).GetProperty("id").GetInt64();
    }

    private static async Task<(decimal Stock, decimal Cost)> StockAsync(ApiTestClient owner, long productId)
    {
        var product = await owner.GetJsonAsync($"{ProductsPath}/{productId}");
        return (Decimal(product, "stockQuantity"), Decimal(product, "costPrice"));
    }

    private static decimal Decimal(JsonElement element, string property) =>
        decimal.Parse(element.GetProperty(property).GetString()!, CultureInfo.InvariantCulture);

    private static async Task<IReadOnlyList<JsonElement>> PurchaseVouchersAsync(ApiTestClient owner, long accountId)
    {
        var page = await owner.GetJsonAsync(
            $"/api/car-wash/fund-entries?scope=BANK_ACCOUNTS&from={Today:yyyy-MM-dd}&to={Today:yyyy-MM-dd}&fundId={accountId}&kind=STOCK_PURCHASE");
        return [.. page.GetProperty("items").EnumerateArray()];
    }
}
