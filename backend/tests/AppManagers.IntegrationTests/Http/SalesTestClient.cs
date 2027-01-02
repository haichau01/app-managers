using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.Shared.Auth.Domain;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Đăng nhập và tạo danh mục, hàng hoá, đơn qua API cho các test bán hàng; mỗi lần gọi đặt tên riêng.</summary>
internal sealed class SalesTestClient(WebApplicationFactory<Program> app, AuthTestServices auth, string connectionString)
{
    public const string DraftsPath = "/api/car-wash/orders/drafts";
    public const string CheckoutPath = "/api/car-wash/orders/checkout";
    public const string OrdersPath = "/api/car-wash/orders";

    public async Task<ApiTestClient> SignInOwnerAsync()
    {
        var client = new ApiTestClient(app);
        await client.LoginAsync(await auth.CreateUserAsync());
        return client;
    }

    public async Task<ApiTestClient> SignInAdministratorAsync()
    {
        var username = await auth.CreateUserAsync();
        await auth.SetRoleAsync(username, UserRole.Administrator);
        var client = new ApiTestClient(app);
        await client.LoginAsync(username);
        return client;
    }

    public async Task<ApiTestClient> SignInCashierAsync()
    {
        var username = await auth.CreateUserAsync();
        await auth.MakeCashierAsync(username);
        var client = new ApiTestClient(app);
        await client.LoginAsync(username);
        return client;
    }

    public static async Task<long> CreateCategoryAsync(ApiTestClient owner)
    {
        var response = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/categories", new { name = $"TM {Guid.NewGuid():N}"[..30] });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadIdAsync(response);
    }

    public static async Task<long> CreateProductAsync(
        ApiTestClient owner,
        long categoryId,
        string name,
        long salePrice,
        bool allowsFractionalQuantity = false,
        bool requiresPriceAtSale = false,
        string costPrice = "0")
    {
        var response = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/products", new
        {
            categoryId,
            name,
            salePrice,
            allowsFractionalQuantity,
            requiresPriceAtSale,
            costPrice,
            status = "ON_SALE",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadIdAsync(response);
    }

    public static object Line(
        long productId,
        string quantity,
        long unitPrice,
        string? discountType = null,
        long? discountAmount = null,
        string? discountPercent = null,
        long? newPrice = null,
        string? note = null,
        long? lineId = null) =>
        new { lineId, productId, quantity, unitPrice, discountType, discountAmount, discountPercent, newPrice, note };

    public static object Draft(
        string clientOrderId,
        IEnumerable<object> lines,
        int? version = null,
        string? licensePlate = null,
        string? orderDiscountType = null,
        long? orderDiscountAmount = null) =>
        new { clientOrderId, version, licensePlate, orderDiscountType, orderDiscountAmount, lines };

    public static async Task<JsonElement> SaveDraftAsync(ApiTestClient client, object draft)
    {
        var response = await client.SendAsync(HttpMethod.Post, DraftsPath, draft);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public static async Task<long> ReadIdAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("id").GetInt64();

    public static object Checkout(object order, long expectedAmountDue, IEnumerable<object> payments) =>
        new { order, paymentAttemptId = Guid.NewGuid().ToString(), expectedAmountDue, payments };

    public static object Cash(Setup setup, long amount) => new { paymentMethodId = setup.CashMethodId, amount };

    public static object Transfer(Setup setup, long amount) => new { paymentMethodId = setup.TransferMethodId, fundId = setup.AccountId, amount };

    /// <summary>Đơn mẫu 6.2: phải trả 1.500.000đ.</summary>
    public static object SampleOrder(string clientOrderId, Setup setup, int? version = null, string? licensePlate = null) => Draft(
        clientOrderId,
        [Line(setup.PackageId, "1", 100_000, "PERCENT", discountPercent: "10"), Line(setup.OilId, "5.5", 280_000, "AMOUNT", discountAmount: 10_000)],
        version: version,
        licensePlate: licensePlate,
        orderDiscountType: "AMOUNT",
        orderDiscountAmount: 75_000);

    public static async Task<JsonElement> CheckoutAsync(ApiTestClient client, object checkout)
    {
        var response = await client.SendAsync(HttpMethod.Post, CheckoutPath, checkout);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    /// <summary>Hàng hoá của đơn mẫu 6.2, quỹ tiền mặt với hình thức Tiền mặt, một tài khoản với hình thức Chuyển khoản.</summary>
    public async Task<Setup> SetupAsync(ApiTestClient owner)
    {
        await CarWashTestData.EnsureCashFundAsync(connectionString);
        var categoryId = await CreateCategoryAsync(owner);
        var package = await CreateProductAsync(owner, categoryId, "Trọn gói 7", 100_000);
        var oil = await CreateProductAsync(owner, categoryId, "Nhớt (lít)", 280_000, allowsFractionalQuantity: true);
        var accountId = await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, "/api/car-wash/funds", new { name = $"TK {Guid.NewGuid():N}"[..20] }));
        var funds = await owner.GetJsonAsync("/api/car-wash/funds");
        var cashFundId = funds.EnumerateArray().Single(fund => fund.GetProperty("kind").GetString() == "CASH").GetProperty("id").GetInt64();
        var cashMethod = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/payment-methods", new { name = $"TM {Guid.NewGuid():N}"[..20], kind = "CASH" });
        var transferMethod = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/payment-methods", new { name = $"CK {Guid.NewGuid():N}"[..20], kind = "BANK_TRANSFER" });
        return new Setup(categoryId, package, oil, cashFundId, await ReadIdAsync(cashMethod), accountId, await ReadIdAsync(transferMethod));
    }
}

internal sealed record Setup(long CategoryId, long PackageId, long OilId, long CashFundId, long CashMethodId, long AccountId, long TransferMethodId);
