using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Nợ của khách ở M21 (F43 phần xem; 6.5 quy tắc 1, 2), cảnh báo trùng số điện thoại, chia trang (Q1, Q2 rà giai đoạn 2) qua
/// HTTP với PostgreSQL thật. Mỗi test đặt tên khách riêng để tìm đúng khách của mình.
/// </summary>
public sealed class CustomerDebtEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string CustomersPath = "/api/car-wash/customers";
    private const string DebtReceiptsPath = "/api/car-wash/debt-receipts";
    private const int PageSize = 50;

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;
    private readonly string _ownerConnectionString;

    public CustomerDebtEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
        _ownerConnectionString = database.ConnectionString;
    }

    // M21 chi tiết: còn nợ, hoá đơn còn nợ, lịch sử thu nợ. Hai hoá đơn nợ 1.000.000đ, thu 1.200.000đ: hoá đơn cũ hết nợ
    [Fact]
    public async Task DetailShowsRemainingDebtOwedInvoicesAndReceipts()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var customerId = await CreateCustomerAsync(owner, UniqueName());
        await SellOnDebtAsync(owner, setup, customerId);
        var newer = await SellOnDebtAsync(owner, setup, customerId);
        await CollectAsync(owner, setup, customerId, 1_200_000);

        var detail = await owner.GetJsonAsync($"{CustomersPath}/{customerId}");

        Assert.Equal(800_000, detail.GetProperty("remainingDebt").GetInt64());
        var owed = detail.GetProperty("owedInvoices").EnumerateArray().Single();
        Assert.Equal(newer.GetProperty("id").GetInt64(), owed.GetProperty("orderId").GetInt64());
        Assert.Equal(800_000, owed.GetProperty("remaining").GetInt64());
        var receipt = detail.GetProperty("debtReceipts").EnumerateArray().Single();
        Assert.Equal(1_200_000, receipt.GetProperty("amount").GetInt64());
        Assert.Equal("ACTIVE", receipt.GetProperty("status").GetString());
    }

    // Bảng 2.2: ở hoá đơn nợ ngày trước thu ngân chỉ thấy mã, ngày, số còn nợ; hoá đơn hôm nay và chủ tiệm thấy đủ
    [Fact]
    public async Task CashierSeesOnlyRemainingDebtOfEarlierInvoices()
    {
        using var owner = await _sales.SignInOwnerAsync();
        using var cashier = await _sales.SignInCashierAsync();
        var setup = await _sales.SetupAsync(owner);
        var customerId = await CreateCustomerAsync(owner, UniqueName());
        var earlier = await SellOnDebtAsync(owner, setup, customerId);
        var today = await SellOnDebtAsync(owner, setup, customerId);
        await using (var connection = new NpgsqlConnection(_ownerConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = new NpgsqlCommand("UPDATE orders SET completed_at = completed_at - interval '2 days' WHERE id = @id", connection);
            command.Parameters.AddWithValue("id", earlier.GetProperty("id").GetInt64());
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        var forCashier = OwedById(await cashier.GetJsonAsync($"{CustomersPath}/{customerId}"));
        var forOwner = OwedById(await owner.GetJsonAsync($"{CustomersPath}/{customerId}"));

        var earlierForCashier = forCashier[earlier.GetProperty("id").GetInt64()];
        Assert.Equal(1_000_000, earlierForCashier.GetProperty("remaining").GetInt64());
        Assert.Equal(JsonValueKind.Null, earlierForCashier.GetProperty("amountDue").ValueKind);
        Assert.Equal(JsonValueKind.Null, earlierForCashier.GetProperty("debtAmount").ValueKind);
        Assert.Equal(1_500_000, forCashier[today.GetProperty("id").GetInt64()].GetProperty("amountDue").GetInt64());
        Assert.Equal(1_500_000, forOwner[earlier.GetProperty("id").GetInt64()].GetProperty("amountDue").GetInt64());
    }

    // Số trang quá lớn, trang quá nhiều dòng hay từ khoá quá dài là lỗi nhập, không làm máy chủ lỗi 500 hay quét bảng vô ích
    [Theory]
    [InlineData("/api/car-wash/customers?page=2147483647")]
    [InlineData("/api/car-wash/customers?search=LONG")]
    [InlineData("/api/car-wash/customers?pageSize=0")]
    [InlineData("/api/car-wash/customers?pageSize=101")]
    [InlineData("/api/car-wash/stock?pageSize=101")]
    [InlineData("/api/car-wash/stock/1/movements?pageSize=101")]
    [InlineData("/api/car-wash/fund-entries?scope=TOTAL&from=2026-01-01&to=2026-01-01&pageSize=101")]
    [InlineData("/api/car-wash/orders?tab=INVOICES&from=2026-01-01&to=2026-01-01&pageSize=101")]
    [InlineData("/api/car-wash/stock?page=2147483647")]
    [InlineData("/api/car-wash/stock?search=LONG")]
    [InlineData("/api/car-wash/stock/1/movements?page=2147483647")]
    [InlineData("/api/car-wash/fund-entries?scope=TOTAL&from=2026-01-01&to=2026-01-01&page=2147483647")]
    public async Task ListsRejectAPageTooLargeOrASearchTooLong(string path)
    {
        using var owner = await _sales.SignInOwnerAsync();

        var response = await owner.GetAsync(path.Replace("LONG", new string('a', 101), StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // M21: lọc Đang nợ, kèm còn nợ và ngày nợ cũ nhất; tổng nợ chỉ chủ tiệm nhận
    [Fact]
    public async Task OwingFilterListsOnlyCustomersInDebtAndOnlyTheOwnerSeesTheTotal()
    {
        using var owner = await _sales.SignInOwnerAsync();
        using var cashier = await _sales.SignInCashierAsync();
        var setup = await _sales.SetupAsync(owner);
        var prefix = UniqueName();
        var debtorId = await CreateCustomerAsync(owner, $"{prefix} nợ");
        await CreateCustomerAsync(owner, $"{prefix} không nợ");
        await SellOnDebtAsync(owner, setup, debtorId);

        var owing = await owner.GetJsonAsync($"{CustomersPath}?filter=OWING&search={Uri.EscapeDataString(prefix)}");
        var all = await cashier.GetJsonAsync($"{CustomersPath}?search={Uri.EscapeDataString(prefix)}");

        var debtor = owing.GetProperty("items").EnumerateArray().Single();
        Assert.Equal(debtorId, debtor.GetProperty("id").GetInt64());
        Assert.Equal(1_000_000, debtor.GetProperty("remainingDebt").GetInt64());
        Assert.Equal(JsonValueKind.String, debtor.GetProperty("oldestDebtAt").ValueKind);
        Assert.True(owing.GetProperty("totalDebt").GetInt64() >= 1_000_000);
        Assert.Equal(2, all.GetProperty("totalCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, all.GetProperty("totalDebt").ValueKind);
    }

    // M21: chỉ ngừng dùng khi hết nợ; khách còn nợ không xoá trống cả số điện thoại lẫn biển số
    [Fact]
    public async Task CustomerInDebtCannotBeDeactivatedOrMadeUnreachable()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var name = UniqueName();
        var customerId = await CreateCustomerAsync(owner, name);
        await SellOnDebtAsync(owner, setup, customerId);

        var deactivate = await owner.SendAsync(HttpMethod.Post, $"{CustomersPath}/{customerId}/deactivate");
        var clearContact = await owner.SendAsync(HttpMethod.Put, $"{CustomersPath}/{customerId}", new { name });
        await CollectAsync(owner, setup, customerId, 1_000_000);
        var deactivateAfterPaying = await owner.SendAsync(HttpMethod.Post, $"{CustomersPath}/{customerId}/deactivate");

        Assert.Equal("CUSTOMER_HAS_DEBT", await ApiTestClient.ReadErrorCodeAsync(deactivate));
        Assert.Equal("DEBTOR_NOT_IDENTIFIABLE", await ApiTestClient.ReadErrorCodeAsync(clearContact));
        Assert.Equal(HttpStatusCode.NoContent, deactivateAfterPaying.StatusCode);
    }

    // M21: số điện thoại trùng thì cảnh báo; khách đang sửa không tính là trùng
    [Fact]
    public async Task PhoneMatchesListOtherCustomersWithTheSamePhone()
    {
        using var cashier = await _sales.SignInCashierAsync();
        var phone = $"0908{Random.Shared.Next(100000, 999999)}";
        var firstId = await CreateCustomerAsync(cashier, "Anh Hai", phone);
        var secondId = await CreateCustomerAsync(cashier, "Chị Hai", phone);

        var matches = await cashier.GetJsonAsync($"{CustomersPath}/phone-matches?phone={phone[..4]}%20{phone[4..]}&exceptCustomerId={secondId}");

        Assert.Equal([firstId], matches.EnumerateArray().Select(match => match.GetProperty("id").GetInt64()));
    }

    // Q2 rà giai đoạn 2: mỗi lần 50 khách
    [Fact]
    public async Task ListIsSplitIntoPagesOfFifty()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var prefix = UniqueName();
        for (var index = 0; index <= PageSize; index++)
        {
            await CreateCustomerAsync(owner, $"{prefix} {index:D2}");
        }

        var first = await owner.GetJsonAsync($"{CustomersPath}?search={Uri.EscapeDataString(prefix)}");
        var second = await owner.GetJsonAsync($"{CustomersPath}?search={Uri.EscapeDataString(prefix)}&page=2");

        Assert.Equal(PageSize + 1, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(PageSize, first.GetProperty("items").GetArrayLength());
        Assert.Equal(1, second.GetProperty("items").GetArrayLength());
    }

    // 8.4: máy tính gửi số dòng vừa một màn
    [Fact]
    public async Task ListUsesTheRequestedPageSize()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var prefix = UniqueName();
        for (var index = 0; index < 3; index++)
        {
            await CreateCustomerAsync(owner, $"{prefix} {index}");
        }

        var second = await owner.GetJsonAsync($"{CustomersPath}?search={Uri.EscapeDataString(prefix)}&page=2&pageSize=2");

        Assert.Equal(3, second.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, second.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, second.GetProperty("items").GetArrayLength());
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static Dictionary<long, JsonElement> OwedById(JsonElement detail) =>
        detail.GetProperty("owedInvoices").EnumerateArray().ToDictionary(invoice => invoice.GetProperty("orderId").GetInt64());

    private static string UniqueName() => $"Khách {Guid.NewGuid():N}"[..16];

    private static async Task<long> CreateCustomerAsync(ApiTestClient client, string name, string? phone = null) =>
        await ReadIdAsync(await client.SendAsync(
            HttpMethod.Post,
            CustomersPath,
            new { name, phone = phone ?? $"0909{Random.Shared.Next(100000, 999999)}" }));

    // Đơn mẫu 1.500.000đ, trả trước 500.000đ tiền mặt, ghi nợ 1.000.000đ (ví dụ 6.5)
    private static Task<JsonElement> SellOnDebtAsync(ApiTestClient owner, Setup setup, long customerId) =>
        CheckoutAsync(owner, new
        {
            order = SampleOrder(Guid.NewGuid().ToString(), setup),
            paymentAttemptId = Guid.NewGuid().ToString(),
            expectedAmountDue = 1_500_000,
            payments = new[] { Cash(setup, 500_000) },
            debtCustomerId = customerId,
        });

    private static async Task CollectAsync(ApiTestClient client, Setup setup, long customerId, long amount)
    {
        var response = await client.SendAsync(HttpMethod.Post, DebtReceiptsPath, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            customerId,
            paymentMethodId = setup.TransferMethodId,
            fundId = setup.AccountId,
            received = amount,
            allocationMode = "OLDEST_FIRST",
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
