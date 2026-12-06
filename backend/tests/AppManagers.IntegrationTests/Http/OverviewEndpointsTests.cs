using System.Globalization;
using System.Net;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Tổng quan M02 (F35) qua HTTP với PostgreSQL thật.</summary>
public sealed class OverviewEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private static readonly TimeZoneInfo Vietnam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public OverviewEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static DateOnly TodayDate => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Vietnam).DateTime);

    private static string Today => TodayDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // F35: số hôm nay khớp M08; giá trị trung bình làm tròn (6.1 quy tắc 19); đơn chờ lâu nhất trước
    [Fact]
    public async Task TodayMatchesTheInvoiceListAndListsOldestDrafts()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        var oldest = await SaveDraftAsync(owner, Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "1", 100_000)], licensePlate: "51A00001"));
        await SaveDraftAsync(owner, Draft(Guid.NewGuid().ToString(), [Line(setup.PackageId, "1", 100_000)]));

        var overview = await owner.GetJsonAsync($"/api/car-wash/overview?from={Today}&to={Today}");
        var orders = await owner.GetJsonAsync($"/api/car-wash/orders?tab=INVOICES&from={Today}&to={Today}");

        var summary = orders.GetProperty("summary");
        var revenue = summary.GetProperty("amount").GetInt64();
        var count = summary.GetProperty("count").GetInt32();
        Assert.Equal(revenue, overview.GetProperty("netRevenue").GetInt64());
        Assert.Equal(count, overview.GetProperty("invoiceCount").GetInt32());
        Assert.Equal(AppManagers.Shared.Common.MoneyRounding.ToWholeDong((decimal)revenue / count), overview.GetProperty("averageOrderValue").GetInt64());
        Assert.True(overview.GetProperty("draftCount").GetInt32() >= 2);
        var drafts = overview.GetProperty("oldestDrafts").EnumerateArray().ToList();
        Assert.InRange(drafts.Count, 2, 5);
        Assert.Contains(drafts, draft => draft.GetProperty("id").GetInt64() == oldest.GetProperty("id").GetInt64());
    }

    // Bảng 2.2: thu ngân chỉ xem hôm nay, máy chủ từ chối tháng này
    [Fact]
    public async Task CashierSeesOnlyToday()
    {
        using var cashier = await _sales.SignInCashierAsync();
        var monthStart = new DateOnly(TodayDate.Year, TodayDate.Month, 1).AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var today = await cashier.SendAsync(HttpMethod.Get, $"/api/car-wash/overview?from={Today}&to={Today}");
        var longer = await cashier.SendAsync(HttpMethod.Get, $"/api/car-wash/overview?from={monthStart}&to={Today}");

        Assert.Equal(HttpStatusCode.OK, today.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, longer.StatusCode);
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();
}
