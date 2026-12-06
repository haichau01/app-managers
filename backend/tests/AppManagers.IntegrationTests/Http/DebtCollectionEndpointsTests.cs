using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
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
    private readonly string _ownerConnectionString;

    public DebtCollectionEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
        _ownerConnectionString = database.ConnectionString;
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

    // 6.5 quy tắc 3, mục 5 thiết kế source base: phiếu thu nợ của hoá đơn cũ bị huỷ đúng lúc đang thu nợ thì không được bỏ
    // qua hoá đơn cũ đó; máy chủ báo số nợ đã đổi để M22 tải lại
    [Fact]
    public async Task DebtReopenedWhileCollectingIsNotSkipped()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, _) = await SellOnDebtAsync(owner, setup);
        var paidOff = await CollectAsync(owner, TransferCollection(setup, customerId, 1_000_000));
        await CheckoutAsync(owner, new
        {
            order = SampleOrder(Guid.NewGuid().ToString(), setup),
            paymentAttemptId = Guid.NewGuid().ToString(),
            expectedAmountDue = 1_500_000,
            payments = new[] { Cash(setup, 500_000) },
            debtCustomerId = customerId,
        });

        // Giả một lần huỷ phiếu thu nợ đang chạy: giữ khoá khách như DebtReceiptCancellationService rồi huỷ phiếu
        await using var connection = new NpgsqlConnection(_ownerConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var cancelling = await connection.BeginTransactionAsync(cancellationToken);
        await using (var command = new NpgsqlCommand(
            """
            SELECT id FROM customers WHERE id = @customerId FOR UPDATE;
            UPDATE debt_receipts SET status = 'CANCELLED', cancel_reason = 'Thu nhầm', cancelled_at = now(), cancelled_by_id = created_by_id
            WHERE id = @receiptId;
            """,
            connection,
            cancelling))
        {
            command.Parameters.AddWithValue("customerId", customerId);
            command.Parameters.AddWithValue("receiptId", paidOff.GetProperty("id").GetInt64());
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        // Tiền mặt dư thì thối, nên nếu bỏ qua hoá đơn cũ máy chủ vẫn nhận và thối nhầm 500.000đ
        var collecting = owner.SendAsync(HttpMethod.Post, DebtReceiptsPath, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            customerId,
            paymentMethodId = setup.CashMethodId,
            received = 1_500_000,
            allocationMode = "OLDEST_FIRST",
        });
        await WaitUntilALockIsAwaitedAsync();
        await cancelling.CommitAsync(cancellationToken);
        var response = await collecting;

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("DEBT_EXCEEDED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // M20: hình thức đã dùng thì không đổi loại; thu nợ cũng là một lần dùng (phiếu có tiền khách đưa, tiền thối của tiền mặt)
    [Fact]
    public async Task PaymentMethodUsedOnlyForDebtCollectionCannotChangeKind()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, _) = await SellOnDebtAsync(owner, setup);
        var methodName = $"Ví {Guid.NewGuid():N}"[..20];
        var walletId = await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, "/api/car-wash/payment-methods", new { name = methodName, kind = "CASH" }));
        await CollectAsync(owner, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            customerId,
            paymentMethodId = walletId,
            received = 100_000,
            allocationMode = "OLDEST_FIRST",
        });

        var response = await owner.SendAsync(
            HttpMethod.Put,
            $"/api/car-wash/payment-methods/{walletId}",
            new { name = methodName, kind = "BANK_TRANSFER", defaultFundId = setup.AccountId });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("PAYMENT_METHOD_KIND_LOCKED", await ApiTestClient.ReadErrorCodeAsync(response));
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

    // NT16 đủ ví dụ 6.5: bán ghi nợ 1.000.000đ (trả 500.000đ tiền mặt), thu nợ 600.000đ chuyển khoản, rồi huỷ hoá đơn. Hoàn
    // 500.000đ tiền mặt và 600.000đ tài khoản ngày huỷ; còn nợ về 0
    [Fact]
    public async Task CancellingAnInvoiceRefundsDebtCollectedIntoEachFund()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, invoice) = await SellOnDebtAsync(owner, setup);
        await CollectAsync(owner, TransferCollection(setup, customerId, 600_000));

        // M09 báo trước đủ số hoàn: phần thu nợ trừ vào hoá đơn, theo quỹ đã nhận
        var detail = await owner.GetJsonAsync($"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}");
        var collection = detail.GetProperty("debtCollections").EnumerateArray().Single();
        Assert.Equal(setup.AccountId, collection.GetProperty("fundId").GetInt64());
        Assert.Equal(600_000, collection.GetProperty("amount").GetInt64());
        Assert.Equal(400_000, detail.GetProperty("remainingDebt").GetInt64());

        var cancelled = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/cancel-invoice", new { reason = "Nhập sai giá" });

        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
        var refunds = (await owner.GetJsonAsync($"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/fund-entries")).EnumerateArray()
            .Where(entry => entry.GetProperty("kind").GetString() == "REFUND")
            .Select(entry => entry.GetProperty("amount").GetInt64())
            .Order();
        Assert.Equal([500_000L, 600_000L], refunds);
        var account = await AccountBalanceAsync(owner, setup.AccountId);
        Assert.Equal(600_000, account.GetProperty("totalOut").GetInt64());
        Assert.Equal(0, account.GetProperty("closing").GetInt64());
        var nothingLeft = await owner.SendAsync(HttpMethod.Post, DebtReceiptsPath, TransferCollection(setup, customerId, 1));
        Assert.Equal("DEBT_EXCEEDED", await ApiTestClient.ReadErrorCodeAsync(nothingLeft));
    }

    // 6.5 quy tắc 4: huỷ phiếu thu nợ thì tiền ra khỏi quỹ ở ngày của phiếu và nợ tăng lại; huỷ lần hai bị từ chối (N33)
    [Fact]
    public async Task CancellingADebtReceiptRestoresTheDebt()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, _) = await SellOnDebtAsync(owner, setup);
        var receipt = await CollectAsync(owner, TransferCollection(setup, customerId, 600_000));
        var path = $"{DebtReceiptsPath}/{receipt.GetProperty("id").GetInt64()}/cancel";

        var cancelled = await owner.SendAsync(HttpMethod.Post, path, new { reason = "Thu nhầm khách" });
        var again = await owner.SendAsync(HttpMethod.Post, path, new { reason = "Thu nhầm khách" });

        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
        Assert.Equal(0, (await AccountBalanceAsync(owner, setup.AccountId)).GetProperty("closing").GetInt64());
        Assert.Equal("DEBT_RECEIPT_ALREADY_CANCELLED", await ApiTestClient.ReadErrorCodeAsync(again));
        var wholeDebt = await CollectAsync(owner, TransferCollection(setup, customerId, 1_000_000));
        Assert.Equal(1_000_000, wholeDebt.GetProperty("amount").GetInt64());
    }

    // 6.5 quy tắc 4: phiếu đã trừ vào hoá đơn đã huỷ thì không huỷ được, vì tiền đã hoàn khi huỷ hoá đơn
    [Fact]
    public async Task DebtReceiptOnACancelledInvoiceCannotBeCancelled()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, invoice) = await SellOnDebtAsync(owner, setup);
        var receipt = await CollectAsync(owner, TransferCollection(setup, customerId, 600_000));
        await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/cancel-invoice", new { reason = "Nhập sai giá" });

        var response = await owner.SendAsync(HttpMethod.Post, $"{DebtReceiptsPath}/{receipt.GetProperty("id").GetInt64()}/cancel", new { reason = "Thu nhầm" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("DEBT_RECEIPT_ON_CANCELLED_INVOICE", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Bảng 2.2, M22: thu ngân thu nợ được nhưng không huỷ phiếu thu nợ
    [Fact]
    public async Task CashierCannotCancelADebtReceipt()
    {
        using var owner = await _sales.SignInOwnerAsync();
        using var cashier = await _sales.SignInCashierAsync();
        var setup = await _sales.SetupAsync(owner);
        var (customerId, _) = await SellOnDebtAsync(owner, setup);
        var receipt = await CollectAsync(cashier, TransferCollection(setup, customerId, 100_000));

        var response = await cashier.SendAsync(HttpMethod.Post, $"{DebtReceiptsPath}/{receipt.GetProperty("id").GetInt64()}/cancel", new { reason = "Thu nhầm" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    // Chờ tới khi PostgreSQL thấy một khoá đang đợi; không đoán bằng thời gian
    private async Task WaitUntilALockIsAwaitedAsync()
    {
        using var giveUp = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        giveUp.CancelAfter(TimeSpan.FromSeconds(10));
        await using var connection = new NpgsqlConnection(_ownerConnectionString);
        await connection.OpenAsync(giveUp.Token);
        await using var command = new NpgsqlCommand(
            "SELECT count(*)::int FROM pg_locks WHERE NOT granted AND pid IN (SELECT pid FROM pg_stat_activity WHERE datname = current_database())",
            connection);
        while ((int)(await command.ExecuteScalarAsync(giveUp.Token))! == 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), giveUp.Token);
        }
    }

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
