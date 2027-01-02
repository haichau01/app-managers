using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Thùng rác của hoá đơn (F54, 6.1 quy tắc 23, ví dụ 6.7) qua HTTP với PostgreSQL thật.</summary>
public sealed class InvoiceTrashEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string TrashPath = $"{OrdersPath}/trash";
    private const string DebtReceiptsPath = "/api/car-wash/debt-receipts";

    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public InvoiceTrashEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, _auth, database.ConnectionString);
    }

    private static string Period
    {
        get
        {
            var today = VietnamClock.DateOf(DateTimeOffset.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return $"from={today}&to={today}";
        }
    }

    // Ví dụ 6.7: bán 1.500.000đ, trả 500.000đ, thu nợ 600.000đ. Xoá thì mọi số về như chưa bán; khôi phục thì về như cũ, làm hai lượt
    [Fact]
    public async Task DeletingTakesEveryNumberBackAndRestoringReturnsThem()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(administrator);
        (await administrator.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{setup.OilId}/start-stock-tracking")).EnsureSuccessStatusCode();
        var (customerId, _) = await SellOnDebtAsync(administrator, setup, customerId: null);
        var untouched = await ReadNumbersAsync(administrator, setup, customerId);
        var (_, invoice) = await SellOnDebtAsync(administrator, setup, customerId);
        await CollectAsync(administrator, setup, customerId, 600_000, IdOf(invoice));
        var sold = await ReadNumbersAsync(administrator, setup, customerId);
        Assert.Equal(untouched.Revenue + 1_500_000, sold.Revenue);
        Assert.Equal(untouched.Cash + 500_000, sold.Cash);
        Assert.Equal(untouched.Account + 600_000, sold.Account);
        Assert.Equal(untouched.Debt + 400_000, sold.Debt);
        Assert.Equal(untouched.OilStock - 5.5m, sold.OilStock);

        for (var round = 0; round < 2; round++)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(administrator, invoice)).StatusCode);

            Assert.Equal(untouched, await ReadNumbersAsync(administrator, setup, customerId));
            Assert.Equal(HttpStatusCode.NotFound, (await administrator.GetAsync($"{OrdersPath}/{IdOf(invoice)}")).StatusCode);

            // Gửi lại khi mạng chậm không trừ lần nữa
            Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(administrator, invoice)).StatusCode);
            Assert.Equal(untouched, await ReadNumbersAsync(administrator, setup, customerId));

            Assert.Equal(HttpStatusCode.NoContent, (await RestoreAsync(administrator, invoice)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await RestoreAsync(administrator, invoice)).StatusCode);
            Assert.Equal(sold, await ReadNumbersAsync(administrator, setup, customerId));
        }

        var logs = (await administrator.GetJsonAsync("/api/audit-logs")).GetProperty("items").EnumerateArray()
            .Select(log => log.GetProperty("action").GetString()).Take(4);
        Assert.Equal(["RESTORE_INVOICE", "TRASH_INVOICE", "RESTORE_INVOICE", "TRASH_INVOICE"], logs);
    }

    // Hoá đơn đã huỷ: phiếu thu và phiếu hoàn tiền cùng mất; kho đã cộng lúc huỷ, không cộng lần nữa
    [Fact]
    public async Task DeletingACancelledInvoiceRemovesTheReceiptAndTheRefund()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(administrator);
        (await administrator.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{setup.OilId}/start-stock-tracking")).EnsureSuccessStatusCode();
        var invoice = await CheckoutAsync(administrator, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Transfer(setup, 1_500_000)]));
        (await administrator.SendAsync(HttpMethod.Post, $"{OrdersPath}/{IdOf(invoice)}/cancel-invoice", new { reason = "Nhập sai" })).EnsureSuccessStatusCode();
        var before = await AccountAsync(administrator, setup.AccountId);
        Assert.Equal((1_500_000, 1_500_000), (Read(before, "totalIn"), Read(before, "totalOut")));

        (await DeleteAsync(administrator, invoice)).EnsureSuccessStatusCode();

        var after = await AccountAsync(administrator, setup.AccountId);
        Assert.Equal((0, 0, 0), (Read(after, "totalIn"), Read(after, "totalOut"), Read(after, "closing")));
        Assert.Equal(0m, await OilStockAsync(administrator, setup));
        (await RestoreAsync(administrator, invoice)).EnsureSuccessStatusCode();
        Assert.Equal("CANCELLED", (await administrator.GetJsonAsync($"{OrdersPath}/{IdOf(invoice)}")).GetProperty("status").GetString());
        Assert.Equal(0m, await OilStockAsync(administrator, setup));
        Assert.Equal(1_500_000, Read(await AccountAsync(administrator, setup.AccountId), "totalOut"));
    }

    // Một phiếu thu nợ trả hai hoá đơn: chặn, không đổi gì; huỷ phiếu thì xoá được
    [Fact]
    public async Task InvoiceSharingADebtReceiptIsKeptUntilTheReceiptIsCancelled()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(administrator);
        var (customerId, first) = await SellOnDebtAsync(administrator, setup, customerId: null);
        await SellOnDebtAsync(administrator, setup, customerId);
        var receiptId = await CollectAsync(administrator, setup, customerId, 1_200_000, orderId: null);
        var before = await ReadNumbersAsync(administrator, setup, customerId);

        var blocked = await DeleteAsync(administrator, first);

        Assert.Equal("INVOICE_SHARES_RECEIPT", await ApiTestClient.ReadErrorCodeAsync(blocked));
        Assert.Equal(before, await ReadNumbersAsync(administrator, setup, customerId));
        (await administrator.SendAsync(HttpMethod.Post, $"{DebtReceiptsPath}/{receiptId}/cancel", new { reason = "Thu nhầm" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(administrator, first)).StatusCode);
    }

    // Máy gửi lại lần thanh toán của hoá đơn đã xoá: không được thành hoá đơn mới, kể cả khi đã hết hạn khôi phục
    [Fact]
    public async Task ResendingTheCheckoutOfADeletedInvoiceCreatesNothing()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(administrator);
        var checkout = Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Transfer(setup, 1_500_000)]);
        var invoice = await CheckoutAsync(administrator, checkout);
        (await DeleteAsync(administrator, invoice)).EnsureSuccessStatusCode();

        var resent = await administrator.SendAsync(HttpMethod.Post, CheckoutPath, checkout);

        Assert.Equal("INVOICE_DELETED", await ApiTestClient.ReadErrorCodeAsync(resent));
        Assert.Equal(0, Read(await AccountAsync(administrator, setup.AccountId), "totalIn"));
    }

    [Fact]
    public async Task TrashListsInvoicesForThirtyDaysThenRefusesToRestore()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(administrator);
        var invoice = await CheckoutAsync(administrator, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        var wrongCode = await administrator.SendAsync(HttpMethod.Delete, $"{OrdersPath}/{IdOf(invoice)}?confirmedCode=HD");
        Assert.Equal("INVOICE_CODE_MISMATCH", await ApiTestClient.ReadErrorCodeAsync(wrongCode));
        (await DeleteAsync(administrator, invoice)).EnsureSuccessStatusCode();
        Assert.Contains(IdOf(invoice), await TrashIdsAsync());

        await _auth.QueryAsync(dbContext => dbContext.Database.ExecuteSqlAsync(
            $"UPDATE orders SET deleted_at = deleted_at - interval '30 days' WHERE id = {IdOf(invoice)}", TestContext.Current.CancellationToken));

        Assert.DoesNotContain(IdOf(invoice), await TrashIdsAsync());
        Assert.Equal("INVOICE_TRASH_EXPIRED", await ApiTestClient.ReadErrorCodeAsync(await RestoreAsync(administrator, invoice)));

        async Task<List<long>> TrashIdsAsync() => [.. (await administrator.GetJsonAsync(TrashPath)).EnumerateArray().Select(IdOf)];
    }

    // Bảng 2.2: chủ tiệm và thu ngân chỉ huỷ hoặc không có quyền; đơn lưu tạm không vào Thùng rác
    [Fact]
    public async Task OwnerCannotDeleteAndDraftsAreNotInvoices()
    {
        using var owner = await _sales.SignInOwnerAsync();
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(owner);
        var draft = await SaveDraftAsync(owner, SampleOrder(Guid.NewGuid().ToString(), setup));
        var path = $"{OrdersPath}/{IdOf(draft)}";

        Assert.Equal(HttpStatusCode.Forbidden, (await owner.SendAsync(HttpMethod.Delete, path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.SendAsync(HttpMethod.Post, $"{path}/restore")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync(TrashPath)).StatusCode);
        Assert.Equal("ORDER_NOT_INVOICE", await ApiTestClient.ReadErrorCodeAsync(await administrator.SendAsync(HttpMethod.Delete, path)));
    }

    // Hai máy cùng xoá: kho chỉ cộng một lần
    [Fact]
    public async Task TwoDevicesDeletingAtOncePutStockBackOnce()
    {
        using var first = await _sales.SignInAdministratorAsync();
        using var second = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(first);
        (await first.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{setup.OilId}/start-stock-tracking")).EnsureSuccessStatusCode();
        for (var round = 0; round < 5; round++)
        {
            var invoice = await CheckoutAsync(first, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));

            var responses = await Task.WhenAll(DeleteAsync(first, invoice), DeleteAsync(second, invoice));

            Assert.All(responses, response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
            Assert.Equal(0m, await OilStockAsync(first, setup));
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static Task<HttpResponseMessage> DeleteAsync(ApiTestClient client, JsonElement invoice) =>
        client.SendAsync(HttpMethod.Delete, $"{OrdersPath}/{IdOf(invoice)}?confirmedCode={invoice.GetProperty("invoiceCode").GetString()}");

    private static Task<HttpResponseMessage> RestoreAsync(ApiTestClient client, JsonElement invoice) =>
        client.SendAsync(HttpMethod.Post, $"{OrdersPath}/{IdOf(invoice)}/restore");

    private static async Task<(long CustomerId, JsonElement Invoice)> SellOnDebtAsync(ApiTestClient client, Setup setup, long? customerId)
    {
        var debtorId = customerId ?? await ReadIdAsync(await client.SendAsync(
            HttpMethod.Post, "/api/car-wash/customers", new { name = "Anh Ba", phone = $"0909{Random.Shared.Next(100000, 999999)}" }));
        var invoice = await CheckoutAsync(client, new
        {
            order = SampleOrder(Guid.NewGuid().ToString(), setup),
            paymentAttemptId = Guid.NewGuid().ToString(),
            expectedAmountDue = 1_500_000,
            payments = new[] { Cash(setup, 500_000) },
            debtCustomerId = debtorId,
        });
        return (debtorId, invoice);
    }

    private static async Task<long> CollectAsync(ApiTestClient client, Setup setup, long customerId, long amount, long? orderId)
    {
        var response = await client.SendAsync(HttpMethod.Post, DebtReceiptsPath, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            customerId,
            paymentMethodId = setup.TransferMethodId,
            fundId = setup.AccountId,
            received = amount,
            allocationMode = orderId is null ? "OLDEST_FIRST" : "SINGLE_INVOICE",
            orderId,
        });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await ReadIdAsync(response);
    }

    private static async Task<Numbers> ReadNumbersAsync(ApiTestClient client, Setup setup, long customerId)
    {
        var invoices = await client.GetJsonAsync($"{OrdersPath}?tab=INVOICES&{Period}");
        var customer = await client.GetJsonAsync($"/api/car-wash/customers/{customerId}");
        return new Numbers(
            Read(invoices.GetProperty("summary"), "amount"),
            Read(await AccountAsync(client, setup.CashFundId), "closing"),
            Read(await AccountAsync(client, setup.AccountId), "closing"),
            customer.GetProperty("owedInvoices").EnumerateArray().Sum(debt => Read(debt, "remaining")),
            customer.GetProperty("debtReceipts").GetArrayLength(),
            await OilStockAsync(client, setup));
    }

    private static async Task<JsonElement> AccountAsync(ApiTestClient client, long fundId) =>
        (await client.GetJsonAsync($"/api/car-wash/funds/balances?{Period}")).GetProperty("funds").EnumerateArray()
            .Single(row => row.GetProperty("fund").GetProperty("id").GetInt64() == fundId)
            .GetProperty("balance");

    private static async Task<decimal> OilStockAsync(ApiTestClient client, Setup setup) =>
        decimal.Parse(
            (await client.GetJsonAsync($"/api/car-wash/products/{setup.OilId}")).GetProperty("stockQuantity").GetString()!, CultureInfo.InvariantCulture);

    private static long IdOf(JsonElement element) => Read(element, "id");

    private static long Read(JsonElement element, string property) => element.GetProperty(property).GetInt64();

    private sealed record Numbers(long Revenue, long Cash, long Account, long Debt, int DebtReceiptCount, decimal OilStock);
}
