using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Dữ liệu để bán ở M03, M06 qua HTTP với PostgreSQL thật (F10, F17, NT01, NT20).</summary>
public sealed class SalesCatalogEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string CatalogPath = "/api/car-wash/sales/catalog";
    private const string PaymentOptionsPath = "/api/car-wash/sales/payment-options";

    private readonly MigratedDatabaseFixture _database;
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public SalesCatalogEndpointsTests(MigratedDatabaseFixture database)
    {
        _database = database;
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    // NT01: hàng hoá mới hiện ngay ở màn tạo đơn; NT20: thu ngân không nhận giá vốn
    [Fact]
    public async Task CashierSeesNewProductWithDiscountButNoCostPrice()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner, parentId: null);
        var productId = await CreateProductAsync(owner, categoryId, "Trọn gói 7", 100_000, discountPercent: "10", costPrice: "30000");
        using var cashier = await SignInCashierAsync();

        var response = await cashier.GetAsync(CatalogPath);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("cost", body, StringComparison.OrdinalIgnoreCase);
        var product = ProductById(JsonDocument.Parse(body).RootElement, productId);
        Assert.Equal(90_000, product.GetProperty("discountedPrice").GetInt64());
        Assert.Equal("tron goi 7", product.GetProperty("unaccentedName").GetString());
        Assert.Equal(categoryId, product.GetProperty("categoryId").GetInt64());
    }

    // F04, T33: danh mục ẩn và con của nó không hiện; F06: hàng hoá ngừng bán không hiện
    [Fact]
    public async Task HiddenCategoriesAndDiscontinuedProductsAreLeftOut()
    {
        using var owner = await SignInOwnerAsync();
        var hiddenParent = await CreateCategoryAsync(owner, parentId: null);
        var childOfHidden = await CreateCategoryAsync(owner, hiddenParent);
        var visible = await CreateCategoryAsync(owner, parentId: null);
        var inHiddenChild = await CreateProductAsync(owner, childOfHidden, "Trong con", 10_000);
        var discontinued = await CreateProductAsync(owner, visible, "Ngừng", 10_000);
        var onSale = await CreateProductAsync(owner, visible, "Đang bán", 10_000);
        await owner.SendAsync(HttpMethod.Post, $"/api/car-wash/categories/{hiddenParent}/hide");
        await owner.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{discontinued}/discontinue");

        var catalog = await owner.GetJsonAsync(CatalogPath);

        var categoryIds = catalog.GetProperty("categories").EnumerateArray().Select(category => category.GetProperty("id").GetInt64()).ToList();
        var productIds = catalog.GetProperty("products").EnumerateArray().Select(product => product.GetProperty("id").GetInt64()).ToList();
        Assert.DoesNotContain(hiddenParent, categoryIds);
        Assert.DoesNotContain(childOfHidden, categoryIds);
        Assert.Contains(visible, categoryIds);
        Assert.DoesNotContain(inHiddenChild, productIds);
        Assert.DoesNotContain(discontinued, productIds);
        Assert.Contains(onSale, productIds);
    }

    // Tiệm không tạo bằng lệnh init: mở màn thanh toán là có sẵn Tiền mặt, Chuyển khoản, mở cùng lúc cũng chỉ một bộ
    [Fact]
    public async Task ShopWithoutPaymentMethodsGetsTheDefaultOnes()
    {
        await using (var connection = new Npgsql.NpgsqlConnection(_database.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = new Npgsql.NpgsqlCommand("DELETE FROM payment_methods; DELETE FROM funds;", connection);
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        using var cashier = await SignInCashierAsync();

        var options = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => cashier.GetJsonAsync(PaymentOptionsPath)));

        Assert.All(options, option => Assert.Equal(
            ["CASH", "BANK_TRANSFER"], option.GetProperty("paymentMethods").EnumerateArray().Select(method => method.GetProperty("kind").GetString())));
        Assert.True(Assert.Single(options[0].GetProperty("accounts").EnumerateArray()).GetProperty("isDefault").GetBoolean());
    }

    // TC F17 (phần M06): hình thức mới dùng được ngay; thu ngân thấy tên tài khoản, không thấy số tài khoản hay số dư
    [Fact]
    public async Task CashierSeesActivePaymentMethodsAndAccountNamesOnly()
    {
        using var owner = await SignInOwnerAsync();
        await CarWashTestData.EnsureCashFundAsync(_database.ConnectionString);
        var accountResponse = await owner.SendAsync(
            HttpMethod.Post,
            "/api/car-wash/funds",
            new { name = $"TK {Guid.NewGuid():N}"[..20], accountNumber = "0123456789", isDefault = true });
        var accountId = (await accountResponse.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("id").GetInt64();
        var methodName = $"Quẹt thẻ {Guid.NewGuid():N}"[..20];
        await owner.SendAsync(HttpMethod.Post, "/api/car-wash/payment-methods", new { name = methodName, kind = "BANK_TRANSFER", defaultFundId = accountId });
        using var cashier = await SignInCashierAsync();

        var response = await cashier.GetAsync(PaymentOptionsPath);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("0123456789", body, StringComparison.Ordinal);
        Assert.DoesNotContain("balance", body, StringComparison.OrdinalIgnoreCase);
        var options = JsonDocument.Parse(body).RootElement;
        var method = options.GetProperty("paymentMethods").EnumerateArray().Single(item => item.GetProperty("name").GetString() == methodName);
        Assert.Equal(accountId, method.GetProperty("defaultFundId").GetInt64());
        var account = options.GetProperty("accounts").EnumerateArray().Single(item => item.GetProperty("id").GetInt64() == accountId);
        Assert.True(account.GetProperty("isDefault").GetBoolean());
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static JsonElement ProductById(JsonElement catalog, long productId) =>
        catalog.GetProperty("products").EnumerateArray().Single(product => product.GetProperty("id").GetInt64() == productId);

    private static async Task<long> CreateCategoryAsync(ApiTestClient owner, long? parentId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/categories", new { name = $"TM {Guid.NewGuid():N}"[..30], parentId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("id").GetInt64();
    }

    private static async Task<long> CreateProductAsync(
        ApiTestClient owner,
        long categoryId,
        string name,
        long salePrice,
        string? discountPercent = null,
        string costPrice = "0")
    {
        var response = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/products", new
        {
            categoryId,
            name,
            salePrice,
            discountType = discountPercent is null ? null : "PERCENT",
            discountPercent,
            costPrice,
            status = "ON_SALE",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("id").GetInt64();
    }

    private async Task<ApiTestClient> SignInOwnerAsync()
    {
        var client = new ApiTestClient(_app);
        await client.LoginAsync(await _auth.CreateUserAsync());
        return client;
    }

    private async Task<ApiTestClient> SignInCashierAsync()
    {
        var username = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(username);
        var client = new ApiTestClient(_app);
        await client.LoginAsync(username);
        return client;
    }

}
