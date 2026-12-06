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
/// Ghi nợ khi thanh toán (F41; mục 4.3 bước 6, 4.8; NT16, NT17) qua HTTP với PostgreSQL thật. Quỹ tiền mặt dùng chung giữa
/// các test, nên chỉ kiểm tra phiếu quỹ của chính đơn.
/// </summary>
public sealed class DebtCheckoutEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string CustomersPath = "/api/car-wash/customers";

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public DebtCheckoutEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static DateOnly Today => VietnamClock.DateOf(DateTimeOffset.UtcNow);

    private static object CheckoutWithDebt(object order, long expectedAmountDue, IEnumerable<object> payments, long debtCustomerId) =>
        new { order, paymentAttemptId = Guid.NewGuid().ToString(), expectedAmountDue, payments, debtCustomerId };

    // NT16, dòng 01/12 của ví dụ 6.5: bán đơn mẫu, trả 500.000đ tiền mặt, ghi nợ 1.000.000đ. Doanh thu đủ 1.500.000đ,
    // quỹ chỉ có phần đã trả. NT17: thu ngân ghi nợ được cho khách đã bật "Cho phép nợ"
    [Fact]
    public async Task CashierRecordsDebtForACustomerAllowedToOwe()
    {
        using var owner = await _sales.SignInOwnerAsync();
        using var cashier = await _sales.SignInCashierAsync();
        var setup = await _sales.SetupAsync(owner);
        var customerId = await CreateCustomerAsync(owner);
        await owner.SendAsync(HttpMethod.Post, $"{CustomersPath}/{customerId}/allow-debt");

        var invoice = await CheckoutAsync(cashier, CheckoutWithDebt(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 500_000)], customerId));

        Assert.Equal("COMPLETED", invoice.GetProperty("status").GetString());
        Assert.Equal(1_500_000, invoice.GetProperty("amountDue").GetInt64());
        Assert.Equal(1_000_000, invoice.GetProperty("debtAmount").GetInt64());
        Assert.Equal(customerId, invoice.GetProperty("customerId").GetInt64());
        var entries = await FundEntriesAsync(owner, invoice);
        Assert.Equal([("SALE", 500_000L)], entries.Select(entry => (entry.GetProperty("kind").GetString(), entry.GetProperty("amount").GetInt64())));
        var revenue = await owner.GetJsonAsync($"{OrdersPath}?tab=INVOICES&from={Today:yyyy-MM-dd}&to={Today:yyyy-MM-dd}&search={invoice.GetProperty("invoiceCode").GetString()}");
        Assert.Equal(1_500_000, revenue.GetProperty("summary").GetProperty("amount").GetInt64());
    }

    // M08: dòng ghi số còn nợ, lọc "Còn nợ" chỉ còn hoá đơn nợ, tổng có "Trong đó còn nợ"
    [Fact]
    public async Task InvoiceListShowsAndFiltersRemainingDebt()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var customerId = await CreateCustomerAsync(owner);
        var plate = $"51D{Random.Shared.Next(10000, 99999)}";
        var owing = await CheckoutAsync(owner, CheckoutWithDebt(SampleOrder(Guid.NewGuid().ToString(), setup, licensePlate: plate), 1_500_000, [Cash(setup, 500_000)], customerId));
        await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup, licensePlate: plate), 1_500_000, [Cash(setup, 1_500_000)]));
        var listPath = $"{OrdersPath}?tab=INVOICES&from={Today:yyyy-MM-dd}&to={Today:yyyy-MM-dd}&search={plate}";

        var all = await owner.GetJsonAsync(listPath);
        var owingOnly = await owner.GetJsonAsync($"{listPath}&filter=OWING");

        Assert.Equal(2, all.GetProperty("summary").GetProperty("count").GetInt32());
        Assert.Equal(1_000_000, all.GetProperty("summary").GetProperty("remainingDebtAmount").GetInt64());
        var item = Assert.Single(owingOnly.GetProperty("items").EnumerateArray());
        Assert.Equal(owing.GetProperty("id").GetInt64(), item.GetProperty("id").GetInt64());
        Assert.Equal(1_000_000, item.GetProperty("remainingDebt").GetInt64());
        Assert.True(owingOnly.GetProperty("summary").GetProperty("isFiltered").GetBoolean());
    }

    // NT17: kể cả gửi thẳng tới máy chủ, thu ngân không ghi nợ cho khách chưa bật "Cho phép nợ"
    [Fact]
    public async Task CashierCannotRecordDebtForACustomerNotAllowedToOwe()
    {
        using var owner = await _sales.SignInOwnerAsync();
        using var cashier = await _sales.SignInCashierAsync();
        var setup = await _sales.SetupAsync(owner);
        var customerId = await CreateCustomerAsync(owner);
        var clientOrderId = Guid.NewGuid().ToString();

        var response = await cashier.SendAsync(HttpMethod.Post, CheckoutPath, CheckoutWithDebt(SampleOrder(clientOrderId, setup), 1_500_000, [Cash(setup, 500_000)], customerId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("DEBT_NOT_ALLOWED", await ApiTestClient.ReadErrorCodeAsync(response));
        var paidInFull = await CheckoutAsync(cashier, Checkout(SampleOrder(clientOrderId, setup), 1_500_000, [Cash(setup, 1_500_000)]));
        Assert.Equal(0, paidInFull.GetProperty("debtAmount").GetInt64());
    }

    // Mục 4.8: chủ tiệm ghi nợ được cho khách chưa bật "Cho phép nợ"; M06: nợ toàn bộ, không có khoản thanh toán
    [Fact]
    public async Task OwnerCanPutTheWholeOrderOnDebt()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var customerId = await CreateCustomerAsync(owner);

        var invoice = await CheckoutAsync(owner, CheckoutWithDebt(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [], customerId));

        Assert.Equal(1_500_000, invoice.GetProperty("debtAmount").GetInt64());
        Assert.Empty(await FundEntriesAsync(owner, invoice));
    }

    // NT16, dòng 04/12 (chưa có thu nợ) và NT09: huỷ hoá đơn có nợ chỉ hoàn phần đã trả lúc bán
    [Fact]
    public async Task CancellingAnInvoiceWithDebtRefundsOnlyWhatWasPaid()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var customerId = await CreateCustomerAsync(owner);
        var invoice = await CheckoutAsync(owner, CheckoutWithDebt(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 500_000)], customerId));

        var cancelled = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/cancel-invoice", new { reason = "Nhập sai giá" });

        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
        var refunds = (await FundEntriesAsync(owner, invoice)).Where(entry => entry.GetProperty("kind").GetString() == "REFUND");
        Assert.Equal([500_000L], refunds.Select(refund => refund.GetProperty("amount").GetInt64()));
    }

    [Fact]
    public async Task DebtForAnUnknownCustomerIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);

        var response = await owner.SendAsync(HttpMethod.Post, CheckoutPath, CheckoutWithDebt(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 500_000)], long.MaxValue));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CUSTOMER_NOT_FOUND", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static async Task<long> CreateCustomerAsync(ApiTestClient client) =>
        await ReadIdAsync(await client.SendAsync(HttpMethod.Post, CustomersPath, new { name = "Anh Ba", phone = $"0909{Random.Shared.Next(100000, 999999)}" }));

    private static async Task<List<JsonElement>> FundEntriesAsync(ApiTestClient owner, JsonElement invoice) =>
        [.. (await owner.GetJsonAsync($"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/fund-entries")).EnumerateArray()];
}
