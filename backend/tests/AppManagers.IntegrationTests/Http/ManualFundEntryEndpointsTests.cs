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
/// Phiếu thu, chi, chuyển quỹ tạo tay và huỷ phiếu (F27, F28; M14; NT12, NT19) qua HTTP với PostgreSQL thật.
/// Quỹ tiền mặt dùng chung giữa các test, nên chỉ kiểm tra số của tài khoản riêng mỗi test.
/// </summary>
public sealed class ManualFundEntryEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string FundEntriesPath = "/api/car-wash/fund-entries";
    private const int ConcurrentSends = 5;

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public ManualFundEntryEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static DateOnly Today => VietnamClock.DateOf(DateTimeOffset.UtcNow);

    private static object Receipt(string key, long fundId, long amount) =>
        new { idempotencyKey = key, kind = "OTHER_IN", amount, fundId, description = "Thu khác" };

    private static object FundTransfer(string key, long fundId, long toFundId, long amount) =>
        new { idempotencyKey = key, kind = "FUND_TRANSFER", amount, fundId, toFundId };

    // NT19: bấm Lưu phiếu hai lần chỉ ghi một phiếu
    [Fact]
    public async Task ReceiptSentTwiceIsWrittenOnce()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var body = Receipt(Guid.NewGuid().ToString(), setup.AccountId, 250_000);

        var first = await CreateAsync(owner, body);
        var second = await CreateAsync(owner, body);

        Assert.Matches("^PT[0-9]{6}$", first.GetProperty("code").GetString());
        Assert.Equal(first.GetProperty("id").GetInt64(), second.GetProperty("id").GetInt64());
        Assert.Equal(250_000, (await AccountBalanceAsync(owner, setup.AccountId)).GetProperty("totalIn").GetInt64());
    }

    // NT19 qua mạng chậm: nhiều lần gửi cùng lúc với cùng mã chỉ ghi một phiếu
    [Fact]
    public async Task ParallelSendsWithTheSameKeyWriteOnce()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var body = Receipt(Guid.NewGuid().ToString(), setup.AccountId, 100_000);

        var responses = await Task.WhenAll(Enumerable.Range(0, ConcurrentSends).Select(_ => owner.SendAsync(HttpMethod.Post, FundEntriesPath, body)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var ids = await Task.WhenAll(responses.Select(ReadIdAsync));
        Assert.Single(ids.Distinct());
        Assert.Equal(100_000, (await AccountBalanceAsync(owner, setup.AccountId)).GetProperty("totalIn").GetInt64());
    }

    // N31, trường hợp 42: cùng mã mà khác số tiền thì từ chối, kèm phiếu đã ghi
    [Fact]
    public async Task ResendWithAnotherAmountIsRejectedWithTheRecordedEntry()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var key = Guid.NewGuid().ToString();
        var recorded = await CreateAsync(owner, Receipt(key, setup.AccountId, 250_000));

        var response = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, Receipt(key, setup.AccountId, 300_000));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", problem.GetProperty("code").GetString());
        Assert.Equal(recorded.GetProperty("id").GetInt64(), problem.GetProperty("documentId").GetInt64());
        Assert.Equal(250_000, (await AccountBalanceAsync(owner, setup.AccountId)).GetProperty("totalIn").GetInt64());
    }

    // NT12 phần tài khoản của ví dụ 6.3: số dư ban đầu 5.000.000đ, thu 1.000.000đ bán hàng, nhận 400.000đ tiền mặt nộp vào.
    // F28: chuyển quỹ không đổi tổng quỹ
    [Fact]
    public async Task TransferFromCashMatchesExample63AndKeepsTheTotal()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await owner.SendAsync(HttpMethod.Put, $"/api/car-wash/funds/{setup.AccountId}/opening", new { openingBalance = 5_000_000, startDate = Today });
        await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));
        var totalBefore = await TotalClosingAsync(owner);

        var transfer = await CreateAsync(owner, FundTransfer(Guid.NewGuid().ToString(), setup.CashFundId, setup.AccountId, 400_000));

        Assert.Matches("^CQ[0-9]{6}$", transfer.GetProperty("code").GetString());
        var account = await AccountBalanceAsync(owner, setup.AccountId);
        Assert.Equal(5_000_000, account.GetProperty("opening").GetInt64());
        Assert.Equal(1_400_000, account.GetProperty("totalIn").GetInt64());
        Assert.Equal(6_400_000, account.GetProperty("closing").GetInt64());
        Assert.Equal(totalBefore, await TotalClosingAsync(owner));
    }

    // 6.1 quy tắc 18: huỷ chuyển quỹ huỷ cả hai đầu, tiền coi như chưa chuyển; N33: huỷ lần hai bị từ chối
    [Fact]
    public async Task CancellingATransferCancelsBothEnds()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var otherAccountId = await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, "/api/car-wash/funds", new { name = $"TK {Guid.NewGuid():N}"[..20] }));
        var transfer = await CreateAsync(owner, FundTransfer(Guid.NewGuid().ToString(), setup.AccountId, otherAccountId, 300_000));
        var path = $"{FundEntriesPath}/{transfer.GetProperty("id").GetInt64()}/cancel";

        var cancelled = await owner.SendAsync(HttpMethod.Post, path, new { reason = "Chuyển nhầm" });
        var again = await owner.SendAsync(HttpMethod.Post, path, new { reason = "Chuyển nhầm" });

        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
        Assert.Equal(0, (await AccountBalanceAsync(owner, setup.AccountId)).GetProperty("closing").GetInt64());
        Assert.Equal(0, (await AccountBalanceAsync(owner, otherAccountId)).GetProperty("closing").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("FUND_ENTRY_ALREADY_CANCELLED", await ApiTestClient.ReadErrorCodeAsync(again));
    }

    // M14: thời gian không trước ngày bắt đầu của quỹ (tài khoản mới bắt đầu hôm nay)
    [Fact]
    public async Task EntryBeforeTheFundStartDateIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);

        var response = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            kind = "OTHER_OUT",
            amount = 100_000,
            fundId = setup.AccountId,
            description = "Phí ngân hàng",
            occurredAt = VietnamClock.StartOf(Today) - TimeSpan.FromHours(1),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_FUND_ENTRY_TIME", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // App gửi giờ kèm độ lệch +07:00; timestamptz chỉ nhận UTC
    [Fact]
    public async Task EntryTimeWithAVietnamOffsetIsRecorded()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var occurredAt = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7));

        var response = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            kind = "OTHER_IN",
            amount = 100_000,
            fundId = setup.AccountId,
            description = "Bán phế liệu",
            occurredAt,
        });

        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    // T43: không ghi phiếu vào tài khoản đã ngừng dùng, nhưng phiếu đã ghi trước đó vẫn huỷ được
    [Fact]
    public async Task InactiveFundTakesNoNewEntryButOldEntriesCanBeCancelled()
    {
        using var owner = await _sales.SignInOwnerAsync();
        await _sales.SetupAsync(owner);
        var accountId = await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, "/api/car-wash/funds", new { name = $"TK {Guid.NewGuid():N}"[..20] }));
        var old = await CreateAsync(owner, Receipt(Guid.NewGuid().ToString(), accountId, 100_000));
        await owner.SendAsync(HttpMethod.Post, $"/api/car-wash/funds/{accountId}/deactivate");

        var rejected = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, Receipt(Guid.NewGuid().ToString(), accountId, 100_000));
        var cancelled = await owner.SendAsync(HttpMethod.Post, $"{FundEntriesPath}/{old.GetProperty("id").GetInt64()}/cancel", new { reason = "Ghi nhầm" });

        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        Assert.Equal("FUND_INACTIVE", await ApiTestClient.ReadErrorCodeAsync(rejected));
        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
    }

    // M14: phiếu tự tạo từ đơn không có nút Huỷ phiếu; máy chủ cũng từ chối
    [Fact]
    public async Task SaleEntryCannotBeCancelledByHand()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var invoice = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        var saleEntry = (await owner.GetJsonAsync($"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/fund-entries")).EnumerateArray().Single();

        var response = await owner.SendAsync(HttpMethod.Post, $"{FundEntriesPath}/{saleEntry.GetProperty("id").GetInt64()}/cancel", new { reason = "Thử huỷ" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("FUND_ENTRY_NOT_MANUAL", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Bảng 2.2: thu ngân không tạo phiếu quỹ
    [Fact]
    public async Task CashierCannotCreateFundEntries()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        using var cashier = await _sales.SignInCashierAsync();

        var response = await cashier.SendAsync(HttpMethod.Post, FundEntriesPath, Receipt(Guid.NewGuid().ToString(), setup.AccountId, 100_000));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static async Task<JsonElement> CreateAsync(ApiTestClient owner, object body)
    {
        var response = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private static async Task<JsonElement> BalancesAsync(ApiTestClient owner) =>
        await owner.GetJsonAsync($"/api/car-wash/funds/balances?from={Today:yyyy-MM-dd}&to={Today:yyyy-MM-dd}");

    private static async Task<JsonElement> AccountBalanceAsync(ApiTestClient owner, long fundId) =>
        (await BalancesAsync(owner)).GetProperty("funds").EnumerateArray()
            .Single(row => row.GetProperty("fund").GetProperty("id").GetInt64() == fundId)
            .GetProperty("balance");

    private static async Task<long> TotalClosingAsync(ApiTestClient owner) =>
        (await BalancesAsync(owner)).GetProperty("total").GetProperty("closing").GetInt64();
}
