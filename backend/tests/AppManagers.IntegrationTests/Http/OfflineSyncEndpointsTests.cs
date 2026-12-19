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
/// Bán khi mất mạng (F48, F49; mục 4.10; NT21–NT23, NT25) qua HTTP với PostgreSQL thật: đơn hợp lệ thành hoá đơn theo giờ bán,
/// đơn vướng vào Chờ xử lý, gửi lại không ghi hai lần; chủ tiệm ghi thành hoá đơn theo quy tắc 8 hoặc bỏ.
/// </summary>
public sealed class OfflineSyncEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string OfflineCheckoutPath = "/api/car-wash/orders/offline-checkout";
    private const string PendingPath = "/api/car-wash/pending-orders";

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;
    private readonly string _connectionString;

    public OfflineSyncEndpointsTests(MigratedDatabaseFixture database)
    {
        _connectionString = database.ConnectionString;
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    // NT21: đơn hợp lệ thành hoá đơn; doanh thu và phiếu thu theo giờ bán; gửi lại trả hoá đơn cũ
    [Fact]
    public async Task ValidOfflineOrderBecomesAnInvoiceAtTheSaleTime()
    {
        using var cashier = await _sales.SignInCashierAsync();
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var soldAt = DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-30));
        var body = await OfflineBodyAsync(cashier, setup, 1_500_000, [Cash(setup, 2_000_000)], soldAt);

        var first = await SendOfflineAsync(cashier, body);
        var again = await SendOfflineAsync(cashier, body);

        Assert.Equal("INVOICE", first.GetProperty("outcome").GetString());
        Assert.Equal(first.GetProperty("orderId").GetInt64(), again.GetProperty("orderId").GetInt64());
        var orderId = first.GetProperty("orderId").GetInt64();
        var order = await owner.GetJsonAsync($"{OrdersPath}/{orderId}");
        Assert.Equal(soldAt.ToUnixTimeSeconds(), order.GetProperty("completedAt").GetDateTimeOffset().ToUnixTimeSeconds());
        var entry = Assert.Single((await owner.GetJsonAsync($"{OrdersPath}/{orderId}/fund-entries")).EnumerateArray());
        Assert.Equal(1_500_000, entry.GetProperty("amount").GetInt64());
        Assert.Equal(soldAt.ToUnixTimeSeconds(), entry.GetProperty("occurredAt").GetDateTimeOffset().ToUnixTimeSeconds());
    }

    // Giờ gửi kèm độ lệch +07:00 vẫn ghi được (timestamptz chỉ nhận UTC)
    [Fact]
    public async Task SaleTimeWithAVietnamOffsetIsRecorded()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var soldAt = DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-30)).ToOffset(TimeSpan.FromHours(7));
        var body = await OfflineBodyAsync(owner, setup, 1_500_000, [Cash(setup, 1_500_000)], soldAt);

        var result = await SendOfflineAsync(owner, body);

        Assert.Equal("INVOICE", result.GetProperty("outcome").GetString());
    }

    // Đơn chỉ vài dòng: thân lớn bất thường bị từ chối, không lưu vào đơn chờ
    [Fact]
    public async Task OversizedOfflineBodyIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var body = new Dictionary<string, object?>((Dictionary<string, object?>)await OfflineBodyAsync(owner, setup, 1_500_000, [Cash(setup, 1_500_000)], DateTimeOffset.UtcNow))
        {
            ["padding"] = new string('x', 100 * 1024),
        };

        var response = await owner.SendAsync(HttpMethod.Post, OfflineCheckoutPath, body);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    // Quy tắc 4: giá trên máy lúc bán khác giá hiện tại vẫn ghi
    [Fact]
    public async Task OldPriceOnThePhoneIsStillRecorded()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var body = await OfflineBodyAsync(owner, setup, 90_000, [Cash(setup, 90_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5)), Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "1", 90_000)]));

        var result = await SendOfflineAsync(owner, body);

        Assert.Equal("INVOICE", result.GetProperty("outcome").GetString());
    }

    // NT22, quy tắc 5: tính lại ra số khác thì vào Chờ xử lý; gửi lại không tạo đơn chờ mới
    [Fact]
    public async Task DifferentAmountGoesToPendingOnce()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var body = await OfflineBodyAsync(owner, setup, 1_600_000, [Cash(setup, 1_600_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5)));

        var first = await SendOfflineAsync(owner, body);
        var again = await SendOfflineAsync(owner, body);

        Assert.Equal("PENDING", first.GetProperty("outcome").GetString());
        Assert.Equal("Máy chủ tính ra số tiền khác", first.GetProperty("blockReason").GetString());
        Assert.Equal(first.GetProperty("pendingOrderId").GetInt64(), again.GetProperty("pendingOrderId").GetInt64());
        var pending = await owner.GetJsonAsync($"{PendingPath}/{first.GetProperty("pendingOrderId").GetInt64()}");
        Assert.Equal(1_600_000, pending.GetProperty("amountKept").GetInt64());
        Assert.Equal(1_500_000, pending.GetProperty("serverAmountDue").GetInt64());
    }

    [Theory]
    [InlineData(-8 * 24 * 60, -8 * 24 * 60 - 10, "Giờ bán cũ hơn 7 ngày")]
    [InlineData(-30, -10, "Giờ bán sớm hơn giờ kết nối lưu kèm đơn")]
    [InlineData(60, -10, "Giờ bán ở tương lai")]
    public async Task SaleTimeOutsideTheRulesGoesToPending(int soldMinutesAgo, int connectedMinutesAgo, string reason)
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var now = DateTimeOffset.UtcNow;
        var body = await OfflineBodyAsync(owner, setup, 1_500_000, [Cash(setup, 1_500_000)], now.Add(TimeSpan.FromMinutes(soldMinutesAgo)), lastConnectedAt: now.Add(TimeSpan.FromMinutes(connectedMinutesAgo)));

        var result = await SendOfflineAsync(owner, body);

        Assert.Equal("PENDING", result.GetProperty("outcome").GetString());
        Assert.Equal(reason, result.GetProperty("blockReason").GetString());
    }

    // Mục 4.7 bước 5: đơn bán thử còn sót trên điện thoại, gửi lên sau lần xoá dữ liệu thử thì vào Chờ xử lý
    [Fact]
    public async Task OrderSoldBeforeTheTestDataResetGoesToPending()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var now = DateTimeOffset.UtcNow;
        await RecordTestDataResetAsync(now.Add(TimeSpan.FromHours(-2)));
        var body = await OfflineBodyAsync(owner, setup, 1_500_000, [Cash(setup, 1_500_000)], now.Add(TimeSpan.FromHours(-3)));

        var result = await SendOfflineAsync(owner, body);

        Assert.Equal("PENDING", result.GetProperty("outcome").GetString());
        Assert.Equal("Giờ bán trước lần xoá dữ liệu thử", result.GetProperty("blockReason").GetString());
    }

    // Quy tắc 5, 6: tiền bán trước ngày bắt đầu đã nằm trong số dư ban đầu của quỹ; ghi nữa là cộng hai lần
    [Fact]
    public async Task OrderSoldBeforeTheFundStartDateWaitsUntilTheOwnerFixesTheFund()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var today = VietnamClock.DateOf(DateTimeOffset.UtcNow);
        await SetFundStartDateAsync(setup.AccountId, today.AddDays(1));

        var result = await SendOfflineAsync(owner, await OfflineBodyAsync(owner, setup, 1_500_000, [Transfer(setup, 1_500_000)], DateTimeOffset.UtcNow));
        var recordPath = $"{PendingPath}/{result.GetProperty("pendingOrderId").GetInt64()}/record";
        var rejected = await owner.SendAsync(HttpMethod.Post, recordPath, new { });
        await SetFundStartDateAsync(setup.AccountId, today);
        var recorded = await owner.SendAsync(HttpMethod.Post, recordPath, new { });

        Assert.Equal("PENDING", result.GetProperty("outcome").GetString());
        Assert.StartsWith("Giờ bán trước ngày bắt đầu của quỹ", result.GetProperty("blockReason").GetString(), StringComparison.Ordinal);
        Assert.Equal("SOLD_BEFORE_FUND_START", await ApiTestClient.ReadErrorCodeAsync(rejected));
        Assert.Equal(HttpStatusCode.OK, recorded.StatusCode);
    }

    // Quy tắc 10: thu ngân không gửi đơn người khác; chủ tiệm gửi hộ thì vào Chờ xử lý
    [Fact]
    public async Task OnlyTheOwnerSendsOnBehalfAndItAlwaysWaits()
    {
        using var cashier = await _sales.SignInCashierAsync();
        using var otherCashier = await _sales.SignInCashierAsync();
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var cashierBody = await OfflineBodyAsync(cashier, setup, 1_500_000, [Cash(setup, 1_500_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5)));

        var byOtherCashier = await otherCashier.SendAsync(HttpMethod.Post, OfflineCheckoutPath, await WithDeviceOfAsync(otherCashier, cashierBody));
        var byOwner = await SendOfflineAsync(owner, await WithDeviceOfAsync(owner, cashierBody));

        Assert.Equal(HttpStatusCode.Forbidden, byOtherCashier.StatusCode);
        Assert.Equal("NOT_SELLER", await ApiTestClient.ReadErrorCodeAsync(byOtherCashier));
        Assert.Equal("Chủ tiệm gửi hộ", byOwner.GetProperty("blockReason").GetString());
    }

    [Fact]
    public async Task OfflineDebtIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var body = await OfflineBodyAsync(owner, setup, 1_500_000, [Cash(setup, 500_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5)), debtCustomerId: 1);

        var response = await owner.SendAsync(HttpMethod.Post, OfflineCheckoutPath, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("OFFLINE_DEBT_NOT_ALLOWED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Quy tắc 8, thu dư: thực giữ 1.600.000đ, máy chủ tính 1.500.000đ: hoá đơn 1.500.000đ, thu khác 100.000đ
    [Fact]
    public async Task RecordingAnOverpaidOrderAddsAnOtherReceipt()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var pendingId = await PendingIdAsync(owner, await OfflineBodyAsync(owner, setup, 1_600_000, [Cash(setup, 2_000_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5))));

        var recorded = await owner.SendAsync(HttpMethod.Post, $"{PendingPath}/{pendingId}/record", new { });

        Assert.Equal(HttpStatusCode.OK, recorded.StatusCode);
        var orderId = (await recorded.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("orderId").GetInt64();
        Assert.Equal(1_500_000, (await owner.GetJsonAsync($"{OrdersPath}/{orderId}")).GetProperty("amountDue").GetInt64());
        var entries = (await owner.GetJsonAsync($"{OrdersPath}/{orderId}/fund-entries")).EnumerateArray()
            .Select(entry => (entry.GetProperty("kind").GetString(), entry.GetProperty("amount").GetInt64()))
            .Order()
            .ToList();
        Assert.Equal([("OTHER_IN", 100_000L), ("SALE", 1_500_000L)], entries);
        var again = await owner.SendAsync(HttpMethod.Post, $"{PendingPath}/{pendingId}/record", new { });
        Assert.Equal("PENDING_ORDER_ALREADY_RESOLVED", await ApiTestClient.ReadErrorCodeAsync(again));
    }

    // Quy tắc 8, thu thiếu: thực giữ 1.400.000đ thì giảm cả đơn thêm 100.000đ, hoá đơn 1.400.000đ
    [Fact]
    public async Task RecordingAnUnderpaidOrderRaisesTheOrderDiscount()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var pendingId = await PendingIdAsync(owner, await OfflineBodyAsync(owner, setup, 1_400_000, [Cash(setup, 1_400_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5))));

        var recorded = await owner.SendAsync(HttpMethod.Post, $"{PendingPath}/{pendingId}/record", new { });

        var orderId = (await recorded.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("orderId").GetInt64();
        var order = await owner.GetJsonAsync($"{OrdersPath}/{orderId}");
        Assert.Equal(1_400_000, order.GetProperty("amountDue").GetInt64());
        Assert.Equal(175_000, order.GetProperty("orderDiscountAmount").GetInt64());
    }

    // M25: chủ tiệm chọn giờ bán khi ghi; giờ ở tương lai thì từ chối và đơn vẫn chờ
    [Fact]
    public async Task RecordingWithASaleTimeInTheFutureIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var pendingId = await PendingIdAsync(owner, await OfflineBodyAsync(owner, setup, 1_400_000, [Cash(setup, 1_400_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5))));

        var rejected = await owner.SendAsync(HttpMethod.Post, $"{PendingPath}/{pendingId}/record", new { soldAt = DateTimeOffset.UtcNow.Add(TimeSpan.FromHours(2)) });
        var recorded = await owner.SendAsync(HttpMethod.Post, $"{PendingPath}/{pendingId}/record", new { });

        Assert.Equal("SOLD_AT_IN_FUTURE", await ApiTestClient.ReadErrorCodeAsync(rejected));
        Assert.Equal(HttpStatusCode.OK, recorded.StatusCode);
    }

    [Fact]
    public async Task DatabaseHealthIsReported()
    {
        using var client = _app.CreateClient();

        var response = await client.GetAsync(new Uri("/api/health/database", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Phòng trọ dùng thật muộn hơn: xoá dữ liệu thử của nó không được làm vướng đơn rửa xe thật
    [Fact]
    public async Task ResettingRentalTestDataDoesNotBlockCarWashOrders()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await RecordTestDataResetAsync(DateTimeOffset.UtcNow, "RESET_RENTAL_TEST_DATA");

        var result = await SendOfflineAsync(owner, await OfflineBodyAsync(owner, setup, 1_500_000, [Cash(setup, 1_500_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5))));

        Assert.Equal("INVOICE", result.GetProperty("outcome").GetString());
    }

    // Giá bán được phép 0đ (5.2, B11): đơn mất mạng có món 0đ vẫn thành hoá đơn, không kẹt ở Chờ xử lý
    [Fact]
    public async Task OfflineOrderWithAFreeLineBecomesAnInvoice()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var order = Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "1", 90_000), Line(setup.PackageId, "1", 0)]);

        var result = await SendOfflineAsync(owner, await OfflineBodyAsync(owner, setup, 90_000, [Cash(setup, 90_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5)), order));

        Assert.Equal("INVOICE", result.GetProperty("outcome").GetString());
    }

    // Mục 4.3 bước 1: lần thu đã vào Chờ xử lý thì thanh toán lại bằng cùng mã không ra hoá đơn thứ hai
    [Fact]
    public async Task PayingAgainOnlineForAPendingOrderDoesNotCreateASecondInvoice()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var order = SampleOrder(Guid.NewGuid().ToString(), setup);
        var body = (Dictionary<string, object?>)await OfflineBodyAsync(owner, setup, 1_600_000, [Cash(setup, 1_600_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5)), order);
        var pendingId = await PendingIdAsync(owner, body);
        var attemptId = JsonSerializer.SerializeToElement(body["checkout"]).GetProperty("paymentAttemptId").GetString();
        var online = new { order, paymentAttemptId = attemptId, expectedAmountDue = 1_500_000, payments = new[] { Cash(setup, 1_500_000) } };

        var whileWaiting = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/checkout", online);
        var recorded = await owner.SendAsync(HttpMethod.Post, $"{PendingPath}/{pendingId}/record", new { });
        var afterRecording = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/checkout", online);

        Assert.Equal("ORDER_ALREADY_PENDING", await ApiTestClient.ReadErrorCodeAsync(whileWaiting));
        var invoiceId = (await recorded.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("orderId").GetInt64();
        var replay = await afterRecording.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(invoiceId, replay.GetProperty("id").GetInt64());
    }

    // Quy tắc 6: bỏ bắt buộc lý do; gửi lại đơn đã bỏ trả trạng thái đã bỏ
    [Fact]
    public async Task DiscardNeedsAReasonAndResendShowsTheDiscard()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var body = await OfflineBodyAsync(owner, setup, 1_600_000, [Cash(setup, 1_600_000)], DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(-5)));
        var pendingId = await PendingIdAsync(owner, body);

        var withoutReason = await owner.SendAsync(HttpMethod.Post, $"{PendingPath}/{pendingId}/discard", new { reason = "" });
        var discarded = await owner.SendAsync(HttpMethod.Post, $"{PendingPath}/{pendingId}/discard", new { reason = "Đã trả lại tiền khách" });
        var resend = await SendOfflineAsync(owner, body);

        Assert.Equal("INVALID_DISCARD_REASON", await ApiTestClient.ReadErrorCodeAsync(withoutReason));
        Assert.Equal(HttpStatusCode.NoContent, discarded.StatusCode);
        Assert.Equal("DISCARDED", resend.GetProperty("pendingStatus").GetString());
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static async Task<object> OfflineBodyAsync(
        ApiTestClient seller,
        Setup setup,
        long expectedAmountDue,
        IEnumerable<object> payments,
        DateTimeOffset soldAt,
        object? order = null,
        DateTimeOffset? lastConnectedAt = null,
        long? debtCustomerId = null)
    {
        var me = await seller.GetJsonAsync("/api/auth/me");
        var syncInfo = await seller.GetJsonAsync("/api/car-wash/sales/sync-info");
        return new Dictionary<string, object?>
        {
            ["checkout"] = new
            {
                order = order ?? SampleOrder(Guid.NewGuid().ToString(), setup),
                paymentAttemptId = Guid.NewGuid().ToString(),
                expectedAmountDue,
                payments,
                debtCustomerId,
            },
            ["sellerId"] = me.GetProperty("userId").GetInt64(),
            ["temporaryCode"] = $"T-{syncInfo.GetProperty("deviceCode").GetString()}-0001",
            ["soldAt"] = soldAt,
            ["lastConnectedAt"] = lastConnectedAt ?? soldAt.Add(TimeSpan.FromMinutes(-10)),
        };
    }

    // Gửi hộ trên chính máy đó: mã tạm theo máy của người gửi
    private static async Task<object> WithDeviceOfAsync(ApiTestClient sender, object body)
    {
        var syncInfo = await sender.GetJsonAsync("/api/car-wash/sales/sync-info");
        var copy = new Dictionary<string, object?>((Dictionary<string, object?>)body)
        {
            ["temporaryCode"] = $"T-{syncInfo.GetProperty("deviceCode").GetString()}-0001",
        };
        return copy;
    }

    private static async Task<JsonElement> SendOfflineAsync(ApiTestClient client, object body)
    {
        var response = await client.SendAsync(HttpMethod.Post, OfflineCheckoutPath, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    // Như lệnh reset-test-data ghi; các test khác bán trong 30 phút gần đây nên không bị ảnh hưởng
    private async Task RecordTestDataResetAsync(DateTimeOffset resetAt, string action = "RESET_TEST_DATA")
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO audit_logs (actor_type, action, entity_type, entity_id, created_at)
            VALUES ('ADMIN', @action, 'shop_settings', 1, @resetAt)
            """,
            connection);
        command.Parameters.AddWithValue("action", action);
        command.Parameters.AddWithValue("resetAt", resetAt);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    // Ghi thẳng vào cơ sở dữ liệu: ngày mai thì API không cho, còn bán từ hôm qua thì vướng lần xoá dữ liệu thử của test khác
    private async Task SetFundStartDateAsync(long fundId, DateOnly startDate)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("UPDATE funds SET start_date = @startDate WHERE id = @fundId", connection);
        command.Parameters.AddWithValue("startDate", startDate);
        command.Parameters.AddWithValue("fundId", fundId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<long> PendingIdAsync(ApiTestClient owner, object body) =>
        (await SendOfflineAsync(owner, body)).GetProperty("pendingOrderId").GetInt64();
}
