using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Thu nợ (F42; M22; 6.5 quy tắc 3; NT16, NT19) qua HTTP với PostgreSQL thật. Mỗi test dùng khách và tài khoản riêng.
/// </summary>
public sealed class DebtCollectionEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string CustomersPath = "/api/car-wash/customers";
    private const string DebtReceiptsPath = "/api/car-wash/debt-receipts";
    private const int ConcurrentRounds = 5;

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public DebtCollectionEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static DateOnly Today => VietnamClock.DateOf(DateTimeOffset.UtcNow);

    private static object TransferCollection(Setup setup, long customerId, long amount, string? key = null) => new
    {
        idempotencyKey = key ?? Guid.NewGuid().ToString(),
        customerId,
        paymentMethodId = setup.TransferMethodId,
        fundId = setup.AccountId,
        received = amount,
        allocationMode = "OLDEST_FIRST",
    };

    // NT16, dòng 03/12 của ví dụ 6.5: thu nợ 600.000đ chuyển khoản; tài khoản tăng, doanh thu không đổi. Thu ngân thu nợ được
    [Fact]
    public async Task CashierCollectsPartOfTheDebtIntoTheAccount()
    {
        using var owner = await _sales.SignInOwnerAsync();
        using var cashier = await _sales.SignInCashierAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, invoice) = await SellOnDebtAsync(owner, setup);

        var receipt = await CollectAsync(cashier, TransferCollection(setup, customerId, 600_000));

        Assert.Matches("^TN[0-9]{6}$", receipt.GetProperty("code").GetString());
        Assert.Equal(600_000, receipt.GetProperty("amount").GetInt64());
        var account = await AccountBalanceAsync(owner, setup.AccountId);
        Assert.Equal(600_000, account.GetProperty("totalIn").GetInt64());
        var revenue = await owner.GetJsonAsync($"{OrdersPath}?tab=INVOICES&from={Today:yyyy-MM-dd}&to={Today:yyyy-MM-dd}&search={invoice.GetProperty("invoiceCode").GetString()}");
        Assert.Equal(1_500_000, revenue.GetProperty("summary").GetProperty("amount").GetInt64());
    }

    // 6.5 quy tắc 3: tiền mặt khách đưa dư thì thối lại, chỉ ghi số thực giữ
    [Fact]
    public async Task CashAboveTheDebtGivesChange()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, _) = await SellOnDebtAsync(owner, setup);

        var receipt = await CollectAsync(owner, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            customerId,
            paymentMethodId = setup.CashMethodId,
            received = 1_200_000,
            allocationMode = "OLDEST_FIRST",
        });

        Assert.Equal(1_000_000, receipt.GetProperty("amount").GetInt64());
        Assert.Equal(200_000, receipt.GetProperty("changeAmount").GetInt64());
    }

    // NT19: bấm Thu nợ hai lần chỉ ghi một phiếu; gửi lại cùng mã mà khác số tiền thì từ chối (N31)
    [Fact]
    public async Task ResendWritesOnceAndAnotherAmountIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, _) = await SellOnDebtAsync(owner, setup);
        var key = Guid.NewGuid().ToString();

        var first = await CollectAsync(owner, TransferCollection(setup, customerId, 300_000, key));
        var again = await CollectAsync(owner, TransferCollection(setup, customerId, 300_000, key));
        var changed = await owner.SendAsync(HttpMethod.Post, DebtReceiptsPath, TransferCollection(setup, customerId, 400_000, key));

        Assert.Equal(first.GetProperty("id").GetInt64(), again.GetProperty("id").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", await ApiTestClient.ReadErrorCodeAsync(changed));
        Assert.Equal(300_000, (await AccountBalanceAsync(owner, setup.AccountId)).GetProperty("totalIn").GetInt64());
    }

    // NT19: hai máy cùng thu nợ một khách không thu quá số còn nợ
    [Fact]
    public async Task TwoDevicesCannotCollectMoreThanTheDebt()
    {
        using var first = await _sales.SignInOwnerAsync();
        using var second = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(first);

        for (var round = 0; round < ConcurrentRounds; round++)
        {
            var (customerId, _) = await SellOnDebtAsync(first, setup);

            var responses = await Task.WhenAll(
                first.SendAsync(HttpMethod.Post, DebtReceiptsPath, TransferCollection(setup, customerId, 700_000)),
                second.SendAsync(HttpMethod.Post, DebtReceiptsPath, TransferCollection(setup, customerId, 700_000)));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(response => response.StatusCode).Order());
            var rejected = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
            Assert.Equal("DEBT_EXCEEDED", await ApiTestClient.ReadErrorCodeAsync(rejected));
        }
    }

    // M22: trừ vào một hoá đơn phải là hoá đơn còn nợ của chính khách đó
    [Fact]
    public async Task InvoiceOfAnotherCustomerCannotBeChosen()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, _) = await SellOnDebtAsync(owner, setup);
        var (_, otherInvoice) = await SellOnDebtAsync(owner, setup);

        var response = await owner.SendAsync(HttpMethod.Post, DebtReceiptsPath, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            customerId,
            paymentMethodId = setup.CashMethodId,
            received = 100_000,
            allocationMode = "SINGLE_INVOICE",
            orderId = otherInvoice.GetProperty("id").GetInt64(),
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("DEBT_EXCEEDED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    // Đơn mẫu 1.500.000đ, trả trước 500.000đ tiền mặt, ghi nợ 1.000.000đ (ví dụ 6.5)
    private static async Task<(long CustomerId, JsonElement Invoice)> SellOnDebtAsync(ApiTestClient owner, Setup setup)
    {
        var customerId = await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, CustomersPath, new { name = "Anh Ba", phone = $"0909{Random.Shared.Next(100000, 999999)}" }));
        var invoice = await CheckoutAsync(owner, new
        {
            order = SampleOrder(Guid.NewGuid().ToString(), setup),
            paymentAttemptId = Guid.NewGuid().ToString(),
            expectedAmountDue = 1_500_000,
            payments = new[] { Cash(setup, 500_000) },
            debtCustomerId = customerId,
        });
        return (customerId, invoice);
    }

    private static async Task<JsonElement> CollectAsync(ApiTestClient client, object body)
    {
        var response = await client.SendAsync(HttpMethod.Post, DebtReceiptsPath, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private static async Task<JsonElement> AccountBalanceAsync(ApiTestClient owner, long fundId) =>
        (await owner.GetJsonAsync($"/api/car-wash/funds/balances?from={Today:yyyy-MM-dd}&to={Today:yyyy-MM-dd}"))
            .GetProperty("funds").EnumerateArray()
            .Single(row => row.GetProperty("fund").GetProperty("id").GetInt64() == fundId)
            .GetProperty("balance");
}
