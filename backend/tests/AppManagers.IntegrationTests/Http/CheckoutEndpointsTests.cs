using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Thanh toán qua HTTP với PostgreSQL thật (F15–F20, F26; mục 4.3; NT04, NT14).</summary>
public sealed class CheckoutEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string CheckoutPath = "/api/car-wash/orders/checkout";

    // Đủ lần để hai yêu cầu thật sự chạy chồng lên nhau ít nhất một lần nếu thiếu khoá
    private const int ConcurrentRounds = 10;

    private readonly MigratedDatabaseFixture _database;
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public CheckoutEndpointsTests(MigratedDatabaseFixture database)
    {
        _database = database;
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, _auth);
    }

    // NT04: đơn mẫu 6.2 trả bằng hai hình thức; F26: hai phiếu thu, đúng quỹ
    [Fact]
    public async Task SampleOrderPaidWithCashAndTransferWritesInvoiceAndTwoReceipts()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);
        using var cashier = await _sales.SignInCashierAsync();

        var invoice = await CheckoutAsync(cashier, Checkout(
            SampleOrder(Guid.NewGuid().ToString(), setup),
            1_500_000,
            [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));

        Assert.Equal("COMPLETED", invoice.GetProperty("status").GetString());
        Assert.Matches("^HD[0-9]{6}$", invoice.GetProperty("invoiceCode").GetString());
        Assert.Matches("^DH[0-9]{6}$", invoice.GetProperty("orderCode").GetString());
        Assert.Equal(1_500_000, invoice.GetProperty("amountDue").GetInt64());
        Assert.Equal(0, invoice.GetProperty("changeAmount").GetInt64());
        var payments = invoice.GetProperty("payments").EnumerateArray().ToList();
        Assert.Equal([500_000L, 1_000_000L], payments.Select(payment => payment.GetProperty("amount").GetInt64()));
        var receipts = await ReceiptsAsync(invoice.GetProperty("id").GetInt64());
        Assert.Equal(2, receipts.Count);
        Assert.All(receipts, receipt => Assert.Matches("^PT[0-9]{6}$", receipt.Code));
        Assert.Contains(receipts, receipt => receipt.FundId == setup.CashFundId && receipt.Amount == 500_000);
        Assert.Contains(receipts, receipt => receipt.FundId == setup.AccountId && receipt.Amount == 1_000_000);
    }

    // F19: đơn 90.000đ, khách đưa 100.000đ: thối 10.000đ, quỹ tăng 90.000đ
    [Fact]
    public async Task CashOverpaymentGivesChangeAndKeepsOnlyTheAmountDue()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);
        var product = await CreateProductAsync(owner, setup.CategoryId, "Trọn gói 5 chỗ", 90_000);

        var invoice = await CheckoutAsync(owner, Checkout(
            Draft(Guid.NewGuid().ToString(), [Line(product, "1", 90_000)]),
            90_000,
            [Cash(setup, 100_000)]));

        Assert.Equal(100_000, invoice.GetProperty("cashReceived").GetInt64());
        Assert.Equal(10_000, invoice.GetProperty("changeAmount").GetInt64());
        Assert.Equal(90_000, invoice.GetProperty("payments")[0].GetProperty("amount").GetInt64());
        Assert.Equal([90_000L], (await ReceiptsAsync(invoice.GetProperty("id").GetInt64())).Select(receipt => receipt.Amount));
    }

    // F20: bấm Hoàn tất 5 lần: 1 hoá đơn, 1 bộ phiếu thu
    [Fact]
    public async Task SubmittingTheSamePaymentFiveTimesWritesOneInvoice()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);
        var checkout = Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]);

        var invoices = new List<JsonElement>();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            invoices.Add(await CheckoutAsync(owner, checkout));
        }

        Assert.Single(invoices.Select(invoice => invoice.GetProperty("invoiceCode").GetString()).Distinct());
        Assert.Single(await ReceiptsAsync(invoices[0].GetProperty("id").GetInt64()));
    }

    // NT14: hai máy cùng bấm Hoàn tất một đơn lưu tạm: đúng 1 hoá đơn; máy kia nhận "đã được thu tiền trên máy khác"
    [Fact]
    public async Task TwoPhonesPayingTheSameDraftProduceOneInvoice()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);
        using var firstPhone = await _sales.SignInCashierAsync();
        using var secondPhone = await _sales.SignInCashierAsync();

        for (var round = 0; round < ConcurrentRounds; round++)
        {
            var clientOrderId = Guid.NewGuid().ToString();
            await SaveDraftAsync(owner, SampleOrder(clientOrderId, setup));
            var order = SampleOrder(clientOrderId, setup, version: 1);

            var responses = await Task.WhenAll(
                firstPhone.SendAsync(HttpMethod.Post, CheckoutPath, Checkout(order, 1_500_000, [Cash(setup, 1_500_000)])),
                secondPhone.SendAsync(HttpMethod.Post, CheckoutPath, Checkout(order, 1_500_000, [Transfer(setup, 1_500_000)])));

            var statuses = responses.Select(response => response.StatusCode).Order().ToArray();
            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], statuses);
            var rejected = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
            Assert.Equal("ALREADY_PAID", await ApiTestClient.ReadErrorCodeAsync(rejected));
            var paid = await responses.Single(response => response.StatusCode == HttpStatusCode.OK)
                .Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
            Assert.Single(await ReceiptsAsync(paid.GetProperty("id").GetInt64()));
        }
    }

    // TC F15: hai máy thanh toán cùng lúc ra hai mã HD khác nhau
    [Fact]
    public async Task ParallelPaymentsOfDifferentOrdersGetDifferentInvoiceCodes()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);
        using var firstPhone = await _sales.SignInCashierAsync();
        using var secondPhone = await _sales.SignInCashierAsync();

        var invoices = await Task.WhenAll(
            CheckoutAsync(firstPhone, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)])),
            CheckoutAsync(secondPhone, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)])));

        Assert.NotEqual(invoices[0].GetProperty("invoiceCode").GetString(), invoices[1].GetProperty("invoiceCode").GetString());
    }

    // 6.1 quy tắc 15: đơn 0đ hoàn tất được, không có khoản thanh toán và phiếu thu
    [Fact]
    public async Task ZeroAmountOrderCompletesWithoutPayments()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);

        var invoice = await CheckoutAsync(owner, Checkout(
            Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "1", 100_000, "PERCENT", discountPercent: "100")]),
            0,
            []));

        Assert.Equal("COMPLETED", invoice.GetProperty("status").GetString());
        Assert.Equal(0, invoice.GetProperty("payments").GetArrayLength());
        Assert.Empty(await ReceiptsAsync(invoice.GetProperty("id").GetInt64()));
    }

    [Fact]
    public async Task PaymentShortOfTheAmountDueIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);

        var response = await owner.SendAsync(HttpMethod.Post, CheckoutPath, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_000_000)]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("PAYMENT_SHORT", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Máy chủ luôn tính lại tiền (6.1): app hiện số khác thì từ chối, không thu theo số người bán không thấy
    [Fact]
    public async Task AmountDueDifferentFromTheServerIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);

        var response = await owner.SendAsync(HttpMethod.Post, CheckoutPath, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_400_000, [Cash(setup, 1_400_000)]));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("AMOUNT_MISMATCH", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // 6.1 quy tắc 11, 6.6 quy tắc 2: giá vốn chép lúc hoàn tất; API không trả giá vốn (mục 6 thiết kế source base)
    [Fact]
    public async Task CostPriceIsCopiedAtCompletionButNotReturned()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);
        var product = await CreateProductAsync(owner, setup.CategoryId, "Nước kính", 50_000, allowsFractionalQuantity: true, costPrice: "12000.5");

        var invoice = await CheckoutAsync(owner, Checkout(Draft(Guid.NewGuid().ToString(), [Line(product, "2.5", 50_000)]), 125_000, [Cash(setup, 125_000)]));

        Assert.DoesNotContain("cost", invoice.GetRawText(), StringComparison.OrdinalIgnoreCase);
        var (unitCost, cost) = await LineCostAsync(invoice.GetProperty("id").GetInt64());
        Assert.Equal(12_000.5m, unitCost);
        Assert.Equal(30_001, cost);
    }

    [Fact]
    public async Task PayingACancelledDraftIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);
        var clientOrderId = Guid.NewGuid().ToString();
        var orderId = (await SaveDraftAsync(owner, SampleOrder(clientOrderId, setup))).GetProperty("id").GetInt64();
        await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-draft", new { });

        var response = await owner.SendAsync(HttpMethod.Post, CheckoutPath, Checkout(SampleOrder(clientOrderId, setup, version: 1), 1_500_000, [Cash(setup, 1_500_000)]));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("ORDER_CANCELLED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // T40: thu ngân gửi lại sang ngày sau vẫn nhận hoá đơn mình đã thu, dù không mở được hoá đơn ngày cũ ở M09
    [Fact]
    public async Task CashierRetryingAfterMidnightStillGetsTheInvoiceTheyCollected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await SetupAsync(owner);
        using var cashier = await _sales.SignInCashierAsync();
        var checkout = Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]);
        var invoice = await CheckoutAsync(cashier, checkout);
        var orderId = invoice.GetProperty("id").GetInt64();
        await ExecuteAsync($"UPDATE orders SET completed_at = completed_at - interval '2 days' WHERE id = {orderId}");

        var replay = await CheckoutAsync(cashier, checkout);
        var view = await cashier.GetAsync($"{OrdersPath}/{orderId}");

        Assert.Equal(invoice.GetProperty("invoiceCode").GetString(), replay.GetProperty("invoiceCode").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, view.StatusCode);
        Assert.Equal("ORDER_NOT_VISIBLE", await ApiTestClient.ReadErrorCodeAsync(view));
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private sealed record Setup(long CategoryId, long PackageId, long OilId, long CashFundId, long CashMethodId, long AccountId, long TransferMethodId);

    private sealed record Receipt(string Code, long FundId, long Amount);

    private static object Checkout(object order, long expectedAmountDue, IEnumerable<object> payments) =>
        new { order, paymentAttemptId = Guid.NewGuid().ToString(), expectedAmountDue, payments };

    private static object Cash(Setup setup, long amount) => new { paymentMethodId = setup.CashMethodId, amount };

    private static object Transfer(Setup setup, long amount) => new { paymentMethodId = setup.TransferMethodId, fundId = setup.AccountId, amount };

    private static object SampleOrder(string clientOrderId, Setup setup, int? version = null) => Draft(
        clientOrderId,
        [Line(setup.PackageId, "1", 100_000, "PERCENT", discountPercent: "10"), Line(setup.OilId, "5.5", 280_000, "AMOUNT", discountAmount: 10_000)],
        version: version,
        orderDiscountType: "AMOUNT",
        orderDiscountAmount: 75_000);

    private static async Task<JsonElement> CheckoutAsync(ApiTestClient client, object checkout)
    {
        var response = await client.SendAsync(HttpMethod.Post, CheckoutPath, checkout);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    // Sản phẩm của đơn mẫu 6.2, quỹ tiền mặt với hình thức Tiền mặt, một tài khoản với hình thức Chuyển khoản
    private async Task<Setup> SetupAsync(ApiTestClient owner)
    {
        await CarWashTestData.EnsureCashFundAsync(_database.ConnectionString);
        var categoryId = await CreateCategoryAsync(owner);
        var package = await CreateProductAsync(owner, categoryId, "Trọn gói 7", 100_000);
        var oil = await CreateProductAsync(owner, categoryId, "Nhớt (lít)", 280_000, allowsFractionalQuantity: true);
        var accountResponse = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/funds", new { name = $"TK {Guid.NewGuid():N}"[..20] });
        var accountId = await ReadIdAsync(accountResponse);
        var funds = await owner.GetJsonAsync("/api/car-wash/funds");
        var cashFundId = funds.EnumerateArray().Single(fund => fund.GetProperty("kind").GetString() == "CASH").GetProperty("id").GetInt64();
        var cashMethod = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/payment-methods", new { name = $"TM {Guid.NewGuid():N}"[..20], kind = "CASH" });
        var transferMethod = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/payment-methods", new { name = $"CK {Guid.NewGuid():N}"[..20], kind = "BANK_TRANSFER" });
        return new Setup(categoryId, package, oil, cashFundId, await ReadIdAsync(cashMethod), accountId, await ReadIdAsync(transferMethod));
    }

    private async Task<List<Receipt>> ReceiptsAsync(long orderId)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT code, fund_id, amount FROM fund_entries WHERE order_id = @id AND kind = 'SALE' AND direction = 'IN' ORDER BY id",
            connection);
        command.Parameters.AddWithValue("id", orderId);
        var receipts = new List<Receipt>();
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            receipts.Add(new Receipt(reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2)));
        }

        return receipts;
    }

    private async Task<(decimal UnitCost, long Cost)> LineCostAsync(long orderId)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT unit_cost_price, cost_amount FROM order_lines WHERE order_id = @id", connection);
        command.Parameters.AddWithValue("id", orderId);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        await reader.ReadAsync(TestContext.Current.CancellationToken);
        return (reader.GetDecimal(0), reader.GetInt64(1));
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
