using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Khách hàng qua HTTP với PostgreSQL thật (F40, M21 phần chưa có nợ).</summary>
public sealed class CustomerEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string CustomersPath = "/api/car-wash/customers";

    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public CustomerEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    // TC F40: tìm được khách theo tên, số điện thoại hoặc biển số
    [Fact]
    public async Task CustomerCreatedByCashierIsFoundByNamePhoneOrPlate()
    {
        using var cashier = await SignInCashierAsync();
        var unique = Guid.NewGuid().ToString("N")[..6];
        var phone = $"0909{Random.Shared.Next(100000, 999999)}";
        var customerId = await CreateAsync(cashier, new { name = $"Nguyễn Văn Đức {unique}", phone = phone[..4] + " " + phone[4..], licensePlate = $"51a-{unique}" });

        var byName = await SearchIdsAsync(cashier, $"van duc {unique}");
        var byPhone = await SearchIdsAsync(cashier, phone);
        var byPlate = await SearchIdsAsync(cashier, $"51A-{unique}".ToLowerInvariant());

        Assert.Contains(customerId, byName);
        Assert.Contains(customerId, byPhone);
        Assert.Contains(customerId, byPlate);
        var customer = await cashier.GetJsonAsync($"{CustomersPath}/{customerId}");
        Assert.Equal(phone, customer.GetProperty("phone").GetString());
        Assert.Equal($"51A-{unique}".ToUpperInvariant(), customer.GetProperty("licensePlate").GetString());
        Assert.False(customer.GetProperty("canOweDebt").GetBoolean());
    }

    [Fact]
    public async Task CashierCanEditContactButNotAllowDebt()
    {
        using var cashier = await SignInCashierAsync();
        var customerId = await CreateAsync(cashier, new { name = "Anh Ba", phone = "0909111222" });

        var edit = await cashier.SendAsync(HttpMethod.Put, $"{CustomersPath}/{customerId}", new { name = "Anh Ba Lâm", phone = "0909111222", licensePlate = "51A-12345" });
        var allowDebt = await cashier.SendAsync(HttpMethod.Post, $"{CustomersPath}/{customerId}/allow-debt");

        Assert.Equal(HttpStatusCode.NoContent, edit.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, allowDebt.StatusCode);
        Assert.Equal("Anh Ba Lâm", (await cashier.GetJsonAsync($"{CustomersPath}/{customerId}")).GetProperty("name").GetString());
    }

    // M21: muốn nợ phải có số điện thoại hoặc biển số
    [Fact]
    public async Task CustomerWithoutPhoneOrPlateCannotOweDebt()
    {
        using var owner = await SignInOwnerAsync();
        var customerId = await CreateAsync(owner, new { name = "Khách không số" });

        var response = await owner.SendAsync(HttpMethod.Post, $"{CustomersPath}/{customerId}/allow-debt");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("DEBTOR_NOT_IDENTIFIABLE", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task DebtorKeepsAPhoneOrPlate()
    {
        using var owner = await SignInOwnerAsync();
        var customerId = await CreateAsync(owner, new { name = "Chị Tư", phone = "0909333444" });
        await owner.SendAsync(HttpMethod.Post, $"{CustomersPath}/{customerId}/allow-debt");

        var response = await owner.SendAsync(HttpMethod.Put, $"{CustomersPath}/{customerId}", new { name = "Chị Tư" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("DEBTOR_NOT_IDENTIFIABLE", await ApiTestClient.ReadErrorCodeAsync(response));
        Assert.True((await owner.GetJsonAsync($"{CustomersPath}/{customerId}")).GetProperty("canOweDebt").GetBoolean());
    }

    [Fact]
    public async Task InvalidPhoneIsRejected()
    {
        using var owner = await SignInOwnerAsync();

        var response = await owner.SendAsync(HttpMethod.Post, CustomersPath, new { name = "Sai số", phone = "1234" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_PHONE", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task OwnerCanDeactivateAndActivateACustomer()
    {
        using var owner = await SignInOwnerAsync();
        var customerId = await CreateAsync(owner, new { name = "Khách cũ" });

        await owner.SendAsync(HttpMethod.Post, $"{CustomersPath}/{customerId}/deactivate");
        var afterDeactivate = await owner.GetJsonAsync($"{CustomersPath}/{customerId}");
        await owner.SendAsync(HttpMethod.Post, $"{CustomersPath}/{customerId}/activate");
        var afterActivate = await owner.GetJsonAsync($"{CustomersPath}/{customerId}");

        Assert.False(afterDeactivate.GetProperty("isActive").GetBoolean());
        Assert.True(afterActivate.GetProperty("isActive").GetBoolean());
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static async Task<long> CreateAsync(ApiTestClient client, object body)
    {
        var response = await client.SendAsync(HttpMethod.Post, CustomersPath, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return created.GetProperty("id").GetInt64();
    }

    private static async Task<List<long>> SearchIdsAsync(ApiTestClient client, string search) =>
        [.. (await client.GetJsonAsync($"{CustomersPath}?search={Uri.EscapeDataString(search)}"))
            .GetProperty("items")
            .EnumerateArray()
            .Select(customer => customer.GetProperty("id").GetInt64())];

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
