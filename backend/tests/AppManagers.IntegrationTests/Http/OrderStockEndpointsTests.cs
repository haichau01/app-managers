using System.Net;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Bật, tắt theo dõi kho ở M11 và kho đi theo hoá đơn (F44; mục 6.6 quy tắc 2, 4, 5) qua HTTP với PostgreSQL thật.
/// Đơn mẫu 6.2 có 5,5 lít Nhớt.
/// </summary>
public sealed class OrderStockEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string ProductsPath = "/api/car-wash/products";

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public OrderStockEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    // Quy tắc 5: chưa có tồn vẫn bán, tồn âm. Quy tắc 4: huỷ hoá đơn cộng lại đúng số đã trừ
    [Fact]
    public async Task CheckoutTakesTrackedStockOutAndCancellingPutsItBack()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);

        var invoice = await SellSampleOrderAsync(owner, setup);
        var afterSale = await StockOfAsync(owner, setup.OilId);
        await CancelInvoiceAsync(owner, invoice);
        var afterCancel = await StockOfAsync(owner, setup.OilId);

        Assert.Equal(-5.5m, afterSale);
        Assert.Equal(0m, afterCancel);
        Assert.Equal(0m, await StockOfAsync(owner, setup.PackageId));
    }

    // Huỷ và tạo lại cũng cộng lại kho; đơn lưu tạm mới chưa trừ kho
    [Fact]
    public async Task CancelAndRecreatePutsStockBack()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        var invoice = await SellSampleOrderAsync(owner, setup);

        var response = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoice}/cancel-and-recreate", new { reason = "Nhập sai giá" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0m, await StockOfAsync(owner, setup.OilId));
    }

    // NT26 phần huỷ: bán khi chưa theo dõi kho, bật theo dõi rồi huỷ hoá đơn cũ: kho không đổi
    [Fact]
    public async Task CancellingASaleMadeBeforeTrackingLeavesStockUnchanged()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var invoice = await SellSampleOrderAsync(owner, setup);
        await StartTrackingAsync(owner, setup.OilId);

        await CancelInvoiceAsync(owner, invoice);

        Assert.Equal(0m, await StockOfAsync(owner, setup.OilId));
    }

    // M11: chỉ tắt theo dõi khi tồn bằng 0
    [Fact]
    public async Task TrackingStopsOnlyWhenStockIsZero()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        var invoice = await SellSampleOrderAsync(owner, setup);

        var whileNegative = await owner.SendAsync(HttpMethod.Post, $"{ProductsPath}/{setup.OilId}/stop-stock-tracking");
        await CancelInvoiceAsync(owner, invoice);
        var atZero = await owner.SendAsync(HttpMethod.Post, $"{ProductsPath}/{setup.OilId}/stop-stock-tracking");

        Assert.Equal("STOCK_NOT_EMPTY", await ApiTestClient.ReadErrorCodeAsync(whileNegative));
        Assert.Equal(HttpStatusCode.NoContent, atZero.StatusCode);
        var product = await owner.GetJsonAsync($"{ProductsPath}/{setup.OilId}");
        Assert.False(product.GetProperty("isStockTracked").GetBoolean());
    }

    // F06: xoá mềm giữ hoá đơn, báo cáo; còn tồn thì chưa xoá; huỷ hoá đơn cũ làm tồn khác 0 thì hàng hiện lại
    [Fact]
    public async Task SoftDeletedProductKeepsItsHistoryAndReturnsWhenStockComesBack()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(administrator);
        await StartTrackingAsync(administrator, setup.OilId);
        await CreateStocktakeAsync(administrator, setup.OilId, quantity: "5.5", bookQuantity: "0");
        var inStock = await SoftDeleteAsync(administrator, setup.OilId);
        var invoice = await SellSampleOrderAsync(administrator, setup);

        var deleted = await SoftDeleteAsync(administrator, setup.OilId);

        Assert.Equal("PRODUCT_STILL_IN_STOCK", await ApiTestClient.ReadErrorCodeAsync(inStock));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await administrator.GetAsync($"{ProductsPath}/{setup.OilId}")).StatusCode);
        Assert.DoesNotContain(
            (await administrator.GetJsonAsync(ProductsPath)).EnumerateArray(), item => item.GetProperty("id").GetInt64() == setup.OilId);
        Assert.DoesNotContain(
            (await administrator.GetJsonAsync("/api/car-wash/sales/catalog")).GetProperty("products").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == setup.OilId);
        Assert.Contains(
            (await administrator.GetJsonAsync($"{OrdersPath}/{invoice}")).GetProperty("lines").EnumerateArray(),
            line => line.GetProperty("productId").GetInt64() == setup.OilId);

        await CancelInvoiceAsync(administrator, invoice);

        Assert.Equal(5.5m, await StockOfAsync(administrator, setup.OilId));
        Assert.Equal(
            "DISCONTINUED", (await administrator.GetJsonAsync($"{ProductsPath}/{setup.OilId}")).GetProperty("status").GetString());
    }

    // Bảng 2.2: chủ tiệm chỉ xoá hẳn được hàng chưa có lịch sử
    [Fact]
    public async Task OwnerCannotSoftDeleteAProduct()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);

        Assert.Equal(HttpStatusCode.Forbidden, (await SoftDeleteAsync(owner, setup.OilId)).StatusCode);
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static Task<HttpResponseMessage> SoftDeleteAsync(ApiTestClient client, long productId) =>
        client.SendAsync(HttpMethod.Post, $"{ProductsPath}/{productId}/soft-delete");

    private static async Task CreateStocktakeAsync(ApiTestClient client, long productId, string quantity, string bookQuantity)
    {
        var lines = new[] { new { productId, quantity, bookQuantity } };
        var response = await client.SendAsync(
            HttpMethod.Post, "/api/car-wash/stock-documents", new { kind = "STOCKTAKE", idempotencyKey = Guid.NewGuid().ToString(), lines });
        response.EnsureSuccessStatusCode();
    }

    private static async Task StartTrackingAsync(ApiTestClient owner, long productId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, $"{ProductsPath}/{productId}/start-stock-tracking");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<long> SellSampleOrderAsync(ApiTestClient owner, Setup setup) =>
        (await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)])))
            .GetProperty("id").GetInt64();

    private static async Task CancelInvoiceAsync(ApiTestClient owner, long orderId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-invoice", new { reason = "Nhập sai giá" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<decimal> StockOfAsync(ApiTestClient owner, long productId) =>
        decimal.Parse(
            (await owner.GetJsonAsync($"{ProductsPath}/{productId}")).GetProperty("stockQuantity").GetString()!,
            System.Globalization.CultureInfo.InvariantCulture);
}
