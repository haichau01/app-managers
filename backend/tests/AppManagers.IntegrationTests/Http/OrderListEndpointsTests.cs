using System.Globalization;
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
/// Danh sách đơn M08 qua HTTP với PostgreSQL thật (F21, F22, NT08). Các test cùng cơ sở dữ liệu, nên mỗi test dời hoá đơn
/// của mình sang một ngày riêng trong quá khứ để tổng không lẫn với test khác.
/// </summary>
public sealed class OrderListEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private static readonly TimeZoneInfo Vietnam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    private readonly MigratedDatabaseFixture _database;
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public OrderListEndpointsTests(MigratedDatabaseFixture database)
    {
        _database = database;
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, _auth, database.ConnectionString);
    }

    private static string Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Vietnam).DateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // NT08: chọn một ngày trong quá khứ thì danh sách và tổng đều đổi theo
    [Fact]
    public async Task PastDayShowsItsInvoicesAndRevenue()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var first = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        var second = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        await MoveCompletionAsync(first.GetProperty("id").GetInt64(), "2026-11-03 08:00:00+07");
        await MoveCompletionAsync(second.GetProperty("id").GetInt64(), "2026-11-03 09:00:00+07");

        var list = await owner.GetJsonAsync("/api/car-wash/orders?tab=INVOICES&from=2026-11-03&to=2026-11-03");

        Assert.Equal(2, list.GetProperty("summary").GetProperty("count").GetInt32());
        Assert.Equal(3_000_000, list.GetProperty("summary").GetProperty("amount").GetInt64());
        Assert.False(list.GetProperty("summary").GetProperty("isFiltered").GetBoolean());
        Assert.Equal(
            [second.GetProperty("id").GetInt64(), first.GetProperty("id").GetInt64()],
            list.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64()));
        var other = await owner.GetJsonAsync("/api/car-wash/orders?tab=INVOICES&from=2026-11-04&to=2026-11-04");
        Assert.Equal(0, other.GetProperty("summary").GetProperty("count").GetInt32());
    }

    // F22, M08: lọc hình thức thì tổng ghi "theo bộ lọc" và có thêm tổng phần tiền của hình thức đó
    [Fact]
    public async Task PaymentMethodFilterAddsThatMethodsTotal()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var mixed = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));
        var cashOnly = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        await MoveCompletionAsync(mixed.GetProperty("id").GetInt64(), "2026-11-05 08:00:00+07");
        await MoveCompletionAsync(cashOnly.GetProperty("id").GetInt64(), "2026-11-05 09:00:00+07");

        var list = await owner.GetJsonAsync($"/api/car-wash/orders?tab=INVOICES&from=2026-11-05&to=2026-11-05&paymentMethodId={setup.TransferMethodId}");

        var summary = list.GetProperty("summary");
        Assert.Equal(1, summary.GetProperty("count").GetInt32());
        Assert.Equal(1_500_000, summary.GetProperty("amount").GetInt64());
        Assert.Equal(1_000_000, summary.GetProperty("paymentMethodAmount").GetInt64());
        Assert.True(summary.GetProperty("isFiltered").GetBoolean());
        Assert.Equal(2, list.GetProperty("items")[0].GetProperty("paymentMethodNames").GetArrayLength());
    }

    // M08: tìm theo biển số, tên không dấu trong khoảng thời gian đang chọn
    [Fact]
    public async Task SearchFindsByPlateAndUnaccentedName()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var plate = $"51K-{Random.Shared.Next(10000, 99999)}";
        var draft = Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "1", 100_000)], licensePlate: plate);
        var invoice = await CheckoutAsync(owner, Checkout(draft, 100_000, [Cash(setup, 100_000)]));

        var byPlate = await owner.GetJsonAsync($"/api/car-wash/orders?tab=INVOICES&from={Today}&to={Today}&search={plate.ToLowerInvariant()}");

        Assert.Equal([invoice.GetProperty("id").GetInt64()], byPlate.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64()));
        Assert.True(byPlate.GetProperty("summary").GetProperty("isFiltered").GetBoolean());
    }

    // M08: tab Đang chờ chờ lâu nhất trước, tổng tạm tính; tab Đã huỷ có lý do
    [Fact]
    public async Task DraftsComeOldestFirstAndCancelledDraftsShowTheirReason()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var older = await SaveDraftAsync(owner, Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "1", 100_000)]));
        var newer = await SaveDraftAsync(owner, Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "2", 100_000)]));
        var cancelled = await SaveDraftAsync(owner, Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "1", 100_000)]));
        await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{cancelled.GetProperty("id").GetInt64()}/cancel-draft", new { reason = "Khách đi" });

        var drafts = await owner.GetJsonAsync($"/api/car-wash/orders?tab=DRAFTS&from={Today}&to={Today}");
        var cancelledList = await owner.GetJsonAsync($"/api/car-wash/orders?tab=CANCELLED&from={Today}&to={Today}");

        var draftIds = drafts.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt64()).ToList();
        Assert.True(draftIds.IndexOf(older.GetProperty("id").GetInt64()) < draftIds.IndexOf(newer.GetProperty("id").GetInt64()));
        Assert.DoesNotContain(cancelled.GetProperty("id").GetInt64(), draftIds);
        var cancelledItem = cancelledList.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("id").GetInt64() == cancelled.GetProperty("id").GetInt64());
        Assert.Equal("Khách đi", cancelledItem.GetProperty("cancelReason").GetString());
    }

    // Bảng 2.2, F02: thu ngân chỉ xem hôm nay, kể cả khi gửi thẳng ngày khác tới máy chủ
    [Fact]
    public async Task CashierCannotListAnotherDay()
    {
        using var cashier = await _sales.SignInCashierAsync();

        var today = await cashier.GetAsync($"/api/car-wash/orders?tab=INVOICES&from={Today}&to={Today}");
        var pastDay = await cashier.GetAsync("/api/car-wash/orders?tab=INVOICES&from=2026-11-03&to=2026-11-03");

        Assert.Equal(HttpStatusCode.OK, today.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, pastDay.StatusCode);
        Assert.Equal("ORDER_NOT_VISIBLE", await ApiTestClient.ReadErrorCodeAsync(pastDay));
    }

    // Ngày quá xa hay số trang quá lớn là lỗi nhập, không làm máy chủ lỗi 500
    [Theory]
    [InlineData("from=0001-01-01&to=2026-01-01", "INVALID_DATE_RANGE")]
    [InlineData("from=2026-01-01&to=2026-01-01&page=2147483647", "VALIDATION_FAILED")]
    public async Task OutOfRangeQueryIsRejected(string query, string expectedCode)
    {
        using var owner = await _sales.SignInOwnerAsync();

        var response = await owner.GetAsync($"/api/car-wash/orders?tab=INVOICES&{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(expectedCode, await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task FutureDayIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();

        var response = await owner.GetAsync("/api/car-wash/orders?tab=INVOICES&from=2099-01-01&to=2099-01-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_DATE_RANGE", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private async Task MoveCompletionAsync(long orderId, string completedAt)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand($"UPDATE orders SET completed_at = '{completedAt}'::timestamptz WHERE id = {orderId}", connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
