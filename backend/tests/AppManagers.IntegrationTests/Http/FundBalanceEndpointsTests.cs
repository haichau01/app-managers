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
/// Số dư quỹ theo kỳ và số dư ban đầu (F25, F28; M12, M13; 6.1 quy tắc 9, 16) qua HTTP với PostgreSQL thật.
/// Các test dùng chung quỹ tiền mặt, nên chỉ kiểm tra số của tài khoản riêng mỗi test và các tổng cộng khớp.
/// </summary>
public sealed class FundBalanceEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string FundsPath = "/api/car-wash/funds";

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public FundBalanceEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static DateOnly Today => VietnamClock.DateOf(DateTimeOffset.UtcNow);

    private static string BalancesPath(DateOnly from, DateOnly to) => $"{FundsPath}/balances?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";

    // NT07 phần số: cuối kỳ tiền mặt + cuối kỳ ngân hàng = cuối kỳ tổng quỹ; F26: tiền thu vào đúng quỹ
    [Fact]
    public async Task SaleRaisesEachFundAndTabsAddUp()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await CheckoutAsync(owner, Checkout(
            SampleOrder(Guid.NewGuid().ToString(), setup),
            1_500_000,
            [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));

        var balances = await owner.GetJsonAsync(BalancesPath(Today, Today));

        var account = FundBalance(balances, setup.AccountId);
        Assert.Equal(0, account.GetProperty("opening").GetInt64());
        Assert.Equal(1_000_000, account.GetProperty("totalIn").GetInt64());
        Assert.Equal(1_000_000, account.GetProperty("closing").GetInt64());
        Assert.True(FundBalance(balances, setup.CashFundId).GetProperty("totalIn").GetInt64() >= 500_000);
        Assert.Equal(
            Closing(balances, "total"),
            Closing(balances, "cash") + Closing(balances, "bankAccounts"));
    }

    // F28: số dư ban đầu nằm trong đầu kỳ, không trong tổng thu (6.1 quy tắc 16); sửa thì ghi nhật ký (M13)
    [Fact]
    public async Task OpeningBalanceGoesIntoOpeningAndIsFlaggedInTheStartPeriod()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);

        var response = await owner.SendAsync(
            HttpMethod.Put,
            $"{FundsPath}/{setup.AccountId}/opening",
            new { openingBalance = 5_000_000, startDate = Today });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var account = FundBalance(await owner.GetJsonAsync(BalancesPath(Today, Today)), setup.AccountId);
        Assert.Equal(5_000_000, account.GetProperty("opening").GetInt64());
        Assert.Equal(0, account.GetProperty("totalIn").GetInt64());
        Assert.True(account.GetProperty("hasStartDateInPeriod").GetBoolean());
        var before = FundBalance(await owner.GetJsonAsync(BalancesPath(Today.AddDays(-7), Today.AddDays(-1))), setup.AccountId);
        Assert.Equal(0, before.GetProperty("closing").GetInt64());
    }

    [Fact]
    public async Task NegativeOpeningBalanceIsAllowed()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);

        await owner.SendAsync(HttpMethod.Put, $"{FundsPath}/{setup.AccountId}/opening", new { openingBalance = -200_000, startDate = Today });

        var account = FundBalance(await owner.GetJsonAsync(BalancesPath(Today, Today)), setup.AccountId);
        Assert.Equal(-200_000, account.GetProperty("closing").GetInt64());
    }

    [Fact]
    public async Task StartDateInTheFutureIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);

        var response = await owner.SendAsync(
            HttpMethod.Put,
            $"{FundsPath}/{setup.AccountId}/opening",
            new { openingBalance = 0, startDate = Today.AddDays(1) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_FUND_START_DATE", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task PeriodEndingInTheFutureIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();

        var response = await owner.GetAsync(BalancesPath(Today, Today.AddDays(1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_DATE_RANGE", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static JsonElement FundBalance(JsonElement balances, long fundId) =>
        balances.GetProperty("funds").EnumerateArray()
            .Single(row => row.GetProperty("fund").GetProperty("id").GetInt64() == fundId)
            .GetProperty("balance");

    private static long Closing(JsonElement balances, string tab) => balances.GetProperty(tab).GetProperty("closing").GetInt64();
}
