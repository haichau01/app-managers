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
/// Giao dịch sổ quỹ M12 và chi tiết phiếu (F25, F27) qua HTTP với PostgreSQL thật. Quỹ tiền mặt dùng chung giữa các test,
/// nên mỗi test lọc theo tài khoản riêng của nó.
/// </summary>
public sealed class FundEntryListEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string FundEntriesPath = "/api/car-wash/fund-entries";

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public FundEntryListEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static DateOnly Today => VietnamClock.DateOf(DateTimeOffset.UtcNow);

    private static string ListPath(string scope, long? fundId = null, string? kind = null)
    {
        var path = $"{FundEntriesPath}?scope={scope}&from={Today:yyyy-MM-dd}&to={Today:yyyy-MM-dd}";
        path += fundId is { } id ? $"&fundId={id}" : "";
        return kind is null ? path : $"{path}&kind={kind}";
    }

    // F25, F27: giao dịch mới nhất trước; phiếu đã huỷ vẫn hiện; phiếu bán hàng có mã hoá đơn để mở M09
    [Fact]
    public async Task AccountEntriesAreListedNewestFirstWithCancelledOnes()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var invoice = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));
        await CreateAsync(owner, new { idempotencyKey = Guid.NewGuid().ToString(), kind = "OTHER_IN", amount = 100_000, fundId = setup.AccountId, description = "Lãi tiền gửi" });
        var fee = await CreateAsync(owner, new { idempotencyKey = Guid.NewGuid().ToString(), kind = "OTHER_OUT", amount = 30_000, fundId = setup.AccountId, description = "Phí ngân hàng" });
        await owner.SendAsync(HttpMethod.Post, $"{FundEntriesPath}/{fee.GetProperty("id").GetInt64()}/cancel", new { reason = "Ngân hàng hoàn phí" });

        var page = await owner.GetJsonAsync(ListPath("BANK_ACCOUNTS", setup.AccountId));

        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(["OTHER_OUT", "OTHER_IN", "SALE"], items.Select(item => item.GetProperty("kind").GetString()));
        Assert.Equal("CANCELLED", items[0].GetProperty("status").GetString());
        Assert.Equal(invoice.GetProperty("invoiceCode").GetString(), items[2].GetProperty("invoiceCode").GetString());
        Assert.Equal(invoice.GetProperty("id").GetInt64(), items[2].GetProperty("orderId").GetInt64());
        Assert.All(items, item => Assert.False(string.IsNullOrEmpty(item.GetProperty("createdByName").GetString())));
    }

    // 6.1 quy tắc 17, M12: chuyển giữa hai tài khoản nằm trọn trong tab Ngân hàng nên hiện xám; tiền mặt nộp vào thì không
    [Fact]
    public async Task TransferIsInternalOnlyWhenBothFundsAreInTheTab()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var otherAccountId = await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, "/api/car-wash/funds", new { name = $"TK {Guid.NewGuid():N}"[..20] }));
        await CreateAsync(owner, new { idempotencyKey = Guid.NewGuid().ToString(), kind = "FUND_TRANSFER", amount = 400_000, fundId = setup.CashFundId, toFundId = setup.AccountId });
        await CreateAsync(owner, new { idempotencyKey = Guid.NewGuid().ToString(), kind = "FUND_TRANSFER", amount = 300_000, fundId = setup.AccountId, toFundId = otherAccountId });

        var items = (await owner.GetJsonAsync(ListPath("BANK_ACCOUNTS", setup.AccountId))).GetProperty("items").EnumerateArray().ToList();

        var betweenAccounts = items.Single(item => item.GetProperty("amount").GetInt64() == 300_000);
        var fromCash = items.Single(item => item.GetProperty("amount").GetInt64() == 400_000);
        Assert.True(betweenAccounts.GetProperty("isInternalTransfer").GetBoolean());
        Assert.False(fromCash.GetProperty("isInternalTransfer").GetBoolean());
        var total = (await owner.GetJsonAsync(ListPath("TOTAL", setup.AccountId))).GetProperty("items").EnumerateArray();
        Assert.All(total, item => Assert.True(item.GetProperty("isInternalTransfer").GetBoolean()));
    }

    // M12: lọc theo loại giao dịch; lọc một quỹ ngoài tab thì không có gì
    [Fact]
    public async Task FiltersNarrowTheList()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Transfer(setup, 1_500_000)]));
        await CreateAsync(owner, new { idempotencyKey = Guid.NewGuid().ToString(), kind = "OTHER_IN", amount = 100_000, fundId = setup.AccountId, description = "Thu khác" });

        var receipts = await owner.GetJsonAsync(ListPath("BANK_ACCOUNTS", setup.AccountId, "OTHER_IN"));
        var outsideTab = await owner.GetJsonAsync(ListPath("CASH", setup.AccountId));

        Assert.Equal(["OTHER_IN"], receipts.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("kind").GetString()));
        Assert.Equal(0, outsideTab.GetProperty("totalCount").GetInt32());
    }

    // M14: chi tiết chuyển quỹ có quỹ bên kia và nút Huỷ phiếu; phiếu bán hàng thì không có nút
    [Fact]
    public async Task DetailTellsWhetherTheEntryCanBeCancelledByHand()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var invoice = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        var saleEntryId = (await owner.GetJsonAsync($"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/fund-entries")).EnumerateArray().Single().GetProperty("id").GetInt64();
        var transfer = await CreateAsync(owner, new { idempotencyKey = Guid.NewGuid().ToString(), kind = "FUND_TRANSFER", amount = 200_000, fundId = setup.CashFundId, toFundId = setup.AccountId, description = "Nộp tiền" });

        var transferDetail = await owner.GetJsonAsync($"{FundEntriesPath}/{transfer.GetProperty("id").GetInt64()}");
        var saleDetail = await owner.GetJsonAsync($"{FundEntriesPath}/{saleEntryId}");

        Assert.True(transferDetail.GetProperty("isManual").GetBoolean());
        Assert.Equal(setup.AccountId, transferDetail.GetProperty("counterpartFundId").GetInt64());
        Assert.Equal("Nộp tiền", transferDetail.GetProperty("description").GetString());
        Assert.False(saleDetail.GetProperty("isManual").GetBoolean());
        Assert.Equal(invoice.GetProperty("invoiceCode").GetString(), saleDetail.GetProperty("invoiceCode").GetString());
    }

    [Fact]
    public async Task UnknownEntryIsNotFound()
    {
        using var owner = await _sales.SignInOwnerAsync();

        var response = await owner.GetAsync($"{FundEntriesPath}/{long.MaxValue}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("FUND_ENTRY_NOT_FOUND", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Bảng 2.2: thu ngân không xem sổ quỹ
    [Fact]
    public async Task CashierCannotListFundEntries()
    {
        using var cashier = await _sales.SignInCashierAsync();

        var response = await cashier.GetAsync(ListPath("CASH"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static async Task<JsonElement> CreateAsync(ApiTestClient owner, object body)
    {
        var response = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }
}
