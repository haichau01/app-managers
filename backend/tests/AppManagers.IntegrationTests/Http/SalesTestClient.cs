using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Đăng nhập và tạo thư mục, sản phẩm, đơn qua API cho các test bán hàng; mỗi lần gọi đặt tên riêng.</summary>
internal sealed class SalesTestClient(WebApplicationFactory<Program> app, AuthTestServices auth)
{
    public const string DraftsPath = "/api/car-wash/orders/drafts";
    public const string OrdersPath = "/api/car-wash/orders";

    public async Task<ApiTestClient> SignInOwnerAsync()
    {
        var client = new ApiTestClient(app);
        await client.LoginAsync(await auth.CreateUserAsync());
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
}
