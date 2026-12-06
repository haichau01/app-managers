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

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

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
