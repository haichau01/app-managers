using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Huỷ hoá đơn và Huỷ và tạo lại qua HTTP với PostgreSQL thật (F24; mục 4.4; NT09, NT13; N33).</summary>
public sealed class CancelInvoiceEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    // Đủ lần để hai yêu cầu thật sự chạy chồng lên nhau ít nhất một lần nếu thiếu khoá
    private const int ConcurrentRounds = 5;

    private static readonly TimeZoneInfo Vietnam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public CancelInvoiceEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, _auth, database.ConnectionString);
    }

    private static string Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Vietnam).DateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // NT09, 6.4: phiếu chi hoàn tiền đúng quỹ đã nhận; phiếu thu cũ giữ nguyên; hoá đơn ra khỏi doanh thu
    [Fact]
    public async Task CancellingAnInvoiceRefundsEachFundAndKeepsTheReceipts()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var invoice = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));
        var orderId = invoice.GetProperty("id").GetInt64();

        var response = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-invoice", new { reason = "Nhập sai giá" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var order = await owner.GetJsonAsync($"{OrdersPath}/{orderId}");
        Assert.Equal("CANCELLED", order.GetProperty("status").GetString());
        Assert.Equal("Nhập sai giá", order.GetProperty("cancelReason").GetString());
        var entries = (await owner.GetJsonAsync($"{OrdersPath}/{orderId}/fund-entries")).EnumerateArray().ToList();
        Assert.Equal(4, entries.Count);
        Assert.Equal(2, entries.Count(entry => entry.GetProperty("kind").GetString() == "SALE" && entry.GetProperty("status").GetString() == "ACTIVE"));
        var refunds = entries.Where(entry => entry.GetProperty("kind").GetString() == "REFUND").ToList();
        Assert.All(refunds, refund => Assert.Equal("OUT", refund.GetProperty("direction").GetString()));
        Assert.All(refunds, refund => Assert.Matches("^PC[0-9]{6}$", refund.GetProperty("code").GetString()));
        Assert.Equal([500_000L, 1_000_000L], refunds.Select(refund => refund.GetProperty("amount").GetInt64()).Order());
        var invoices = await owner.GetJsonAsync($"/api/car-wash/orders?tab=INVOICES&from={Today}&to={Today}");
        Assert.DoesNotContain(orderId, invoices.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64()));
    }

    // M09: lý do huỷ hoá đơn 3–200 ký tự
    [Fact]
    public async Task InvoiceCancelReasonShorterThanThreeCharactersIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var invoice = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));

        var response = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/cancel-invoice", new { reason = "ab" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_CANCEL_REASON", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Bảng 2.2: thu ngân không huỷ hoá đơn, không xem phiếu quỹ
    [Fact]
    public async Task CashierCannotCancelAnInvoiceOrSeeItsFundEntries()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        using var cashier = await _sales.SignInCashierAsync();
        var invoice = await CheckoutAsync(cashier, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        var orderId = invoice.GetProperty("id").GetInt64();

        var cancel = await cashier.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-invoice", new { reason = "Thử huỷ" });
        var recreate = await cashier.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-and-recreate", new { reason = "Thử huỷ" });
        var entries = await cashier.GetAsync($"{OrdersPath}/{orderId}/fund-entries");

        Assert.Equal(HttpStatusCode.Forbidden, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, recreate.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, entries.StatusCode);
    }

    // N33: hai máy cùng huỷ: chỉ huỷ một lần, không tạo phiếu chi lần hai
    [Fact]
    public async Task TwoOwnersCancellingAtOnceRefundOnlyOnce()
    {
        using var first = await _sales.SignInOwnerAsync();
        using var second = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(first);

        for (var round = 0; round < ConcurrentRounds; round++)
        {
            var invoice = await CheckoutAsync(first, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
            var orderId = invoice.GetProperty("id").GetInt64();

            var responses = await Task.WhenAll(
                first.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-invoice", new { reason = "Máy một huỷ" }),
                second.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-invoice", new { reason = "Máy hai huỷ" }));

            Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], responses.Select(response => response.StatusCode).Order());
            var rejected = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
            Assert.Equal("ORDER_ALREADY_CANCELLED", await ApiTestClient.ReadErrorCodeAsync(rejected));
            var refunds = (await first.GetJsonAsync($"{OrdersPath}/{orderId}/fund-entries")).EnumerateArray()
                .Count(entry => entry.GetProperty("kind").GetString() == "REFUND");
            Assert.Equal(1, refunds);
        }
    }

    // NT13: hoá đơn cũ Đã huỷ; đơn lưu tạm mới đủ 2 dòng, đúng giá và giảm giá; thanh toán lại cùng ngày, cùng hình thức:
    // doanh thu ngày vẫn 1.500.000đ, mỗi quỹ có thu cũ, chi hoàn và thu mới bù trừ nhau
    [Fact]
    public async Task CancelAndRecreateCopiesTheOrderAndRepaymentKeepsTodaysRevenue()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var plate = $"51R-{Random.Shared.Next(10000, 99999)}";
        var invoice = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup, licensePlate: plate), 1_500_000, [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));
        var oldId = invoice.GetProperty("id").GetInt64();

        var response = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{oldId}/cancel-and-recreate", new { reason = "Sai hình thức" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var recreated = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("DRAFT", recreated.GetProperty("status").GetString());
        Assert.Equal(oldId, recreated.GetProperty("recreatedFromOrderId").GetInt64());
        Assert.Equal(plate, recreated.GetProperty("licensePlate").GetString());
        Assert.Equal(1_500_000, recreated.GetProperty("amountDue").GetInt64());
        var lines = recreated.GetProperty("lines").EnumerateArray().ToList();
        Assert.Equal(2, lines.Count);
        Assert.Equal("PERCENT", lines[0].GetProperty("discountType").GetString());
        Assert.Equal(280_000, lines[1].GetProperty("unitPrice").GetInt64());
        Assert.Equal(0, recreated.GetProperty("payments").GetArrayLength());
        Assert.Equal("CANCELLED", (await owner.GetJsonAsync($"{OrdersPath}/{oldId}")).GetProperty("status").GetString());

        var reopened = Draft(
            recreated.GetProperty("clientOrderId").GetString()!,
            lines.Select(line => Line(
                line.GetProperty("productId").GetInt64(),
                line.GetProperty("quantity").GetString()!,
                line.GetProperty("unitPrice").GetInt64(),
                line.GetProperty("discountType").GetString(),
                discountAmount: line.GetProperty("discountAmount").ValueKind == JsonValueKind.Null ? null : line.GetProperty("discountAmount").GetInt64(),
                discountPercent: line.GetProperty("discountPercent").ValueKind == JsonValueKind.Null ? null : line.GetProperty("discountPercent").GetString(),
                lineId: line.GetProperty("id").GetInt64())),
            version: recreated.GetProperty("version").GetInt32(),
            licensePlate: plate,
            orderDiscountType: "AMOUNT",
            orderDiscountAmount: 75_000);
        var repaid = await CheckoutAsync(owner, Checkout(reopened, 1_500_000, [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));

        var todayByPlate = await owner.GetJsonAsync($"/api/car-wash/orders?tab=INVOICES&from={Today}&to={Today}&search={plate}");
        Assert.Equal(1, todayByPlate.GetProperty("summary").GetProperty("count").GetInt32());
        Assert.Equal(1_500_000, todayByPlate.GetProperty("summary").GetProperty("amount").GetInt64());
        Assert.Equal(repaid.GetProperty("id").GetInt64(), todayByPlate.GetProperty("items")[0].GetProperty("id").GetInt64());
        var oldEntries = (await owner.GetJsonAsync($"{OrdersPath}/{oldId}/fund-entries")).EnumerateArray().ToList();
        var newEntries = (await owner.GetJsonAsync($"{OrdersPath}/{repaid.GetProperty("id").GetInt64()}/fund-entries")).EnumerateArray().ToList();
        Assert.Equal(1_500_000, NetAmount(oldEntries.Concat(newEntries)));
    }

    [Fact]
    public async Task CancelInvoiceOnADraftPointsToCancelDraft()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var draft = await SaveDraftAsync(owner, SampleOrder(Guid.NewGuid().ToString(), setup));

        var response = await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{draft.GetProperty("id").GetInt64()}/cancel-invoice", new { reason = "Không cần" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("ORDER_NOT_COMPLETED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static long NetAmount(IEnumerable<JsonElement> entries) =>
        entries.Sum(entry => entry.GetProperty("direction").GetString() == "IN" ? entry.GetProperty("amount").GetInt64() : -entry.GetProperty("amount").GetInt64());
}
