using System.Globalization;
using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Báo cáo doanh thu 3 cấp M15–M17 (F30–F32, F47) qua HTTP với PostgreSQL thật. Số liệu theo ví dụ 6.2 và 6.6.</summary>
public sealed class ReportEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string ReportsPath = "/api/car-wash/reports";
    private const string StockDocumentsPath = "/api/car-wash/stock-documents";

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public ReportEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static readonly TimeZoneInfo Vietnam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    private static string Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Vietnam).DateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Period => $"from={Today}&to={Today}";

    // NT06, NT18: ba cấp cùng số của đơn mẫu; nhớt có giá vốn 210.000đ/lít theo 6.6 nên lợi nhuận gộp 259.286đ
    [Fact]
    public async Task ThreeLevelsShowTheSampleOrderWithCostAndProfit()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await TrackOilAt210000Async(owner, setup.OilId);
        var invoice = await SellSampleOrderAsync(owner, setup);

        var category = FindRow((await owner.GetJsonAsync($"{ReportsPath}/categories?{Period}")).GetProperty("rows"), setup.CategoryId, "categoryId");
        var products = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}&categoryId={setup.CategoryId}");
        var invoices = await owner.GetJsonAsync($"{ReportsPath}/products/{setup.OilId}/invoices?{Period}&categoryId={setup.CategoryId}");

        Assert.Equal("6.5", category.GetProperty("quantity").GetString());
        Assert.Equal(1_500_000, category.GetProperty("netRevenue").GetInt64());
        Assert.Equal(1_155_000, category.GetProperty("costAmount").GetInt64());
        Assert.Equal(2, products.GetProperty("productCount").GetInt32());
        Assert.Equal(1_500_000, products.GetProperty("netRevenue").GetInt64());
        var oil = FindRow(products.GetProperty("rows"), setup.OilId, "productId");
        Assert.Equal(1_414_286, oil.GetProperty("netRevenue").GetInt64());
        Assert.Equal(259_286, oil.GetProperty("grossProfit").GetInt64());
        var totals = invoices.GetProperty("totals");
        Assert.Equal(1, totals.GetProperty("invoiceCount").GetInt32());
        Assert.Equal(1_540_000, totals.GetProperty("listAmount").GetInt64());
        Assert.Equal(125_714, totals.GetProperty("difference").GetInt64());
        var line = Assert.Single(invoices.GetProperty("items").EnumerateArray());
        Assert.Equal(invoice, line.GetProperty("orderId").GetInt64());
        Assert.Equal("5.5", line.GetProperty("quantity").GetString());
        Assert.Equal(259_286, line.GetProperty("grossProfit").GetInt64());
    }

    // NT05: tổng doanh thu M08 (không tìm, không lọc) khớp tổng cấp 1 và cấp 2 cùng thời gian; hoá đơn đã huỷ không tính
    [Fact]
    public async Task ReportTotalsMatchTheInvoiceListAndSkipCancelledInvoices()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await SellSampleOrderAsync(owner, setup);
        var cancelled = await SellSampleOrderAsync(owner, setup);
        await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{cancelled}/cancel-invoice", new { reason = "Nhập sai giá" });

        var orders = await owner.GetJsonAsync($"{OrdersPath}?tab=INVOICES&{Period}");
        var categories = await owner.GetJsonAsync($"{ReportsPath}/categories?{Period}");
        var products = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}");
        var mine = FindRow(categories.GetProperty("rows"), setup.CategoryId, "categoryId");

        var invoiceTotal = orders.GetProperty("summary").GetProperty("amount").GetInt64();
        Assert.Equal(invoiceTotal, categories.GetProperty("netRevenue").GetInt64());
        Assert.Equal(invoiceTotal, products.GetProperty("netRevenue").GetInt64());
        Assert.Equal(1_500_000, mine.GetProperty("netRevenue").GetInt64());
    }

    // NT15: cha = bán trực tiếp ở cha + các con; tổng chỉ cộng cha. Chuyển con sang cha khác không đổi báo cáo đã bán
    [Fact]
    public async Task ParentCategoryIncludesChildrenAndKeepsSaleTimeTree()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var childId = await CreateChildCategoryAsync(owner, setup.CategoryId);
        var childProduct = await CreateProductAsync(owner, childId, "Nhớt hộp", 50_000);
        await SellAsync(owner, setup, childProduct, 2, 50_000);
        await SellAsync(owner, setup, setup.PackageId, 1, 100_000);
        var otherParent = await CreateCategoryAsync(owner);
        await owner.SendAsync(HttpMethod.Put, $"/api/car-wash/categories/{childId}/parent", new { parentId = otherParent });

        var report = await owner.GetJsonAsync($"{ReportsPath}/categories?{Period}");
        var products = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}&categoryId={setup.CategoryId}");

        var parent = FindRow(report.GetProperty("rows"), setup.CategoryId, "categoryId");
        Assert.Equal(200_000, parent.GetProperty("netRevenue").GetInt64());
        var children = parent.GetProperty("children").EnumerateArray().ToList();
        Assert.Equal(2, children.Count);
        Assert.Contains(children, row => row.GetProperty("categoryId").GetInt64() == childId && row.GetProperty("netRevenue").GetInt64() == 100_000);
        Assert.Contains(children, row => row.GetProperty("isDirect").GetBoolean() && row.GetProperty("netRevenue").GetInt64() == 100_000);
        Assert.DoesNotContain(report.GetProperty("rows").EnumerateArray(), row => row.GetProperty("categoryId").GetInt64() == otherParent);
        Assert.Equal(200_000, products.GetProperty("netRevenue").GetInt64());
    }

    // Mục 4.5: con bán dưới hai cha khác nhau thì M16 mở từ dòng con của M15 chỉ lấy phần bán dưới cha đó, tổng khớp M15
    [Fact]
    public async Task ChildRowTotalMatchesProductReportAfterTheChildMoves()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var childId = await CreateChildCategoryAsync(owner, setup.CategoryId);
        var childProduct = await CreateProductAsync(owner, childId, "Nhớt hộp", 50_000);
        await SellAsync(owner, setup, childProduct, 2, 50_000);
        var otherParent = await CreateCategoryAsync(owner);
        await owner.SendAsync(HttpMethod.Put, $"/api/car-wash/categories/{childId}/parent", new { parentId = otherParent });
        await SellAsync(owner, setup, childProduct, 1, 50_000);

        var report = await owner.GetJsonAsync($"{ReportsPath}/categories?{Period}");
        var underFirstParent = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}&categoryId={childId}&parentCategoryId={setup.CategoryId}");
        var underOtherParent = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}&categoryId={childId}&parentCategoryId={otherParent}");
        var wholeChild = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}&categoryId={childId}");
        var invoices = await owner.GetJsonAsync($"{ReportsPath}/products/{childProduct}/invoices?{Period}&categoryId={childId}&parentCategoryId={setup.CategoryId}");

        var firstChildRow = FindRow(FindRow(report.GetProperty("rows"), setup.CategoryId, "categoryId").GetProperty("children"), childId, "categoryId");
        Assert.Equal(100_000, firstChildRow.GetProperty("netRevenue").GetInt64());
        Assert.Equal(100_000, underFirstParent.GetProperty("netRevenue").GetInt64());
        Assert.Equal(50_000, underOtherParent.GetProperty("netRevenue").GetInt64());
        Assert.Equal(150_000, wholeChild.GetProperty("netRevenue").GetInt64());
        Assert.Single(invoices.GetProperty("items").EnumerateArray());
    }

    // NT10: đổi tên, giá, danh mục của hàng hoá không đổi báo cáo đã bán
    [Fact]
    public async Task EditingAProductKeepsTheSoldNameAndCategory()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await SellAsync(owner, setup, setup.PackageId, 1, 100_000);
        var otherCategory = await CreateCategoryAsync(owner);
        await owner.SendAsync(HttpMethod.Put, $"/api/car-wash/products/{setup.PackageId}", new
        {
            categoryId = otherCategory,
            name = "Trọn gói mới",
            salePrice = 150_000,
            allowsFractionalQuantity = false,
            requiresPriceAtSale = false,
            costPrice = "0",
            status = "ON_SALE",
        });

        var products = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}&categoryId={setup.CategoryId}");
        var invoices = await owner.GetJsonAsync($"{ReportsPath}/products/{setup.PackageId}/invoices?{Period}");

        var package = FindRow(products.GetProperty("rows"), setup.PackageId, "productId");
        Assert.Equal("Trọn gói 7", package.GetProperty("productName").GetString());
        Assert.Equal(100_000, package.GetProperty("netRevenue").GetInt64());
        Assert.Equal("Trọn gói 7", invoices.GetProperty("productName").GetString());
    }

    // 6.6 quy tắc 3: hàng theo dõi kho có giá vốn 0 thì "Chưa có giá vốn"; dịch vụ giá vốn 0 thì không
    [Fact]
    public async Task TrackedProductWithoutCostIsFlagged()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var start = await owner.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{setup.OilId}/start-stock-tracking");
        Assert.Equal(HttpStatusCode.NoContent, start.StatusCode);
        await SellSampleOrderAsync(owner, setup);

        var products = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}&categoryId={setup.CategoryId}");

        Assert.True(FindRow(products.GetProperty("rows"), setup.OilId, "productId").GetProperty("hasMissingCost").GetBoolean());
        Assert.False(FindRow(products.GetProperty("rows"), setup.PackageId, "productId").GetProperty("hasMissingCost").GetBoolean());
    }

    // M16: tìm theo mã hoặc tên không dấu; tổng theo bộ lọc
    [Fact]
    public async Task ProductSearchFiltersRowsAndTotal()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await SellSampleOrderAsync(owner, setup);

        var products = await owner.GetJsonAsync($"{ReportsPath}/products?{Period}&categoryId={setup.CategoryId}&search=nhot");

        Assert.True(products.GetProperty("isFiltered").GetBoolean());
        Assert.Equal(1, products.GetProperty("productCount").GetInt32());
        Assert.Equal(1_414_286, products.GetProperty("netRevenue").GetInt64());
    }

    // NT20, bảng 2.2: thu ngân không mở được báo cáo
    [Fact]
    public async Task CashierCannotOpenReports()
    {
        using var cashier = await _sales.SignInCashierAsync();

        var response = await cashier.SendAsync(HttpMethod.Get, $"{ReportsPath}/categories?{Period}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static JsonElement FindRow(JsonElement rows, long id, string idProperty) =>
        rows.EnumerateArray().Single(row => row.GetProperty(idProperty).GetInt64() == id);

    private static async Task<long> SellSampleOrderAsync(ApiTestClient owner, Setup setup) =>
        (await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)])))
            .GetProperty("id").GetInt64();

    // Một dòng không giảm giá: phải trả = số lượng × đơn giá
    private static async Task SellAsync(ApiTestClient owner, Setup setup, long productId, int quantity, long unitPrice)
    {
        var order = Draft(Guid.NewGuid().ToString(), [Line(productId, quantity.ToString(CultureInfo.InvariantCulture), unitPrice)]);
        await CheckoutAsync(owner, Checkout(order, quantity * unitPrice, [Cash(setup, quantity * unitPrice)]));
    }

    private static async Task<long> CreateChildCategoryAsync(ApiTestClient owner, long parentId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/categories", new { name = $"Con {Guid.NewGuid():N}"[..30], parentId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadIdAsync(response);
    }

    // 6.6: tồn ban đầu 10 lít giá 200.000đ, nhập 20 lít giá 215.000đ: giá vốn 210.000đ
    private static async Task TrackOilAt210000Async(ApiTestClient owner, long oilId)
    {
        var start = await owner.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{oilId}/start-stock-tracking");
        Assert.Equal(HttpStatusCode.NoContent, start.StatusCode);
        await CreateStockDocumentAsync(owner, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            kind = "OPENING",
            lines = new[] { new { productId = oilId, quantity = "10", unitPrice = 200_000L, bookQuantity = "0" } },
        });
        await CreateStockDocumentAsync(owner, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            kind = "PURCHASE",
            lines = new[] { new { productId = oilId, quantity = "20", unitPrice = 215_000L } },
        });
    }

    private static async Task CreateStockDocumentAsync(ApiTestClient owner, object document)
    {
        var response = await owner.SendAsync(HttpMethod.Post, StockDocumentsPath, document);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
