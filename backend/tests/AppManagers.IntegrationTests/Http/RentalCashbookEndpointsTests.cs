using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Sổ quỹ khu (PF17, PF22, mục 17.9) với PostgreSQL thật: số dư, chống trùng, chuyển quỹ trong khu và giữa hai khu.</summary>
public sealed class RentalCashbookEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly RentalTestApp _app = new(database);

    [Fact]
    public async Task BalancesFollowReceiptExpenseTransferAndCancellation()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await NewPropertyAsync(superAdmin);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, property.Id);
        using var managerScope = manager;
        var bankId = await AddBankAccountAsync(manager, property, "VCB", openingBalance: 1_000_000);

        var receipt = await CreateAsync(manager, property, Receipt(property.CashFundId, 500_000));
        var expense = await CreateAsync(manager, property, Expense(property.CashFundId, 120_000));
        var transfer = await CreateAsync(manager, property, Transfer(property.CashFundId, bankId, 80_000));

        Assert.Equal($"{property.Code}-PT00001", receipt.Code);
        Assert.Equal($"{property.Code}-PC00001", expense.Code);
        Assert.Equal($"{property.Code}-CQ00001", transfer.Code);
        Assert.Equal((300_000, 1_080_000), await BalancesAsync(manager, property, bankId));

        (await CancelAsync(manager, property, transfer.Id)).EnsureSuccessStatusCode();
        Assert.Equal((380_000, 1_000_000), await BalancesAsync(manager, property, bankId));

        (await CancelAsync(manager, property, expense.Id)).EnsureSuccessStatusCode();
        Assert.Equal((500_000, 1_000_000), await BalancesAsync(manager, property, bankId));
        await AssertErrorAsync(await CancelAsync(manager, property, expense.Id), HttpStatusCode.Conflict, "FUND_ENTRY_ALREADY_CANCELLED");

        // Huỷ rồi vẫn còn để tra cứu: thu, chi, hai dòng chuyển quỹ
        var page = await manager.GetJsonAsync($"{property.Path}/fund-entries");
        Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, page.GetProperty("items").EnumerateArray().Count(item => item.GetProperty("status").GetString() == "CANCELLED"));
    }

    [Fact]
    public async Task ResendingRecordsOnce()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await NewPropertyAsync(superAdmin);
        var bankId = await AddBankAccountAsync(superAdmin, property, "VCB", openingBalance: 0);
        var body = Transfer(property.CashFundId, bankId, 70_000);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SendAsync(superAdmin, property, body)));

        var codes = new HashSet<string>();
        foreach (var response in responses)
        {
            codes.Add((await ReadReferenceAsync(response)).Code);
        }

        Assert.Single(codes);
        Assert.Equal((-70_000, 70_000), await BalancesAsync(superAdmin, property, bankId));
        await AssertErrorAsync(
            await SendAsync(superAdmin, property, body with { Amount = 70_001 }), HttpStatusCode.Conflict, IdempotencyCheck.KeyReusedCode);
        await AssertErrorAsync(
            await SendAsync(superAdmin, property, body with { IdempotencyKey = "1" }), HttpStatusCode.BadRequest, IdempotencyCheck.InvalidKeyCode);
    }

    // Mục 17.2: quỹ của khu khác như không có, cả khi ghép vào đường dẫn của khu mình
    [Fact]
    public async Task ManagerCannotTouchFundsOrEntriesOfAnotherProperty()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var own = await NewPropertyAsync(superAdmin);
        var other = await NewPropertyAsync(superAdmin);
        var otherEntry = await CreateAsync(superAdmin, other, Receipt(other.CashFundId, 10_000));
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, own.Id);
        using var managerScope = manager;

        await AssertErrorAsync(await SendAsync(manager, own, Receipt(other.CashFundId, 1_000)), HttpStatusCode.NotFound, "FUND_NOT_FOUND");
        await AssertErrorAsync(
            await SendAsync(manager, own, Transfer(own.CashFundId, other.CashFundId, 1_000)), HttpStatusCode.NotFound, "FUND_NOT_FOUND");
        await AssertErrorAsync(
            await manager.SendAsync(HttpMethod.Put, $"{own.Path}/funds/{other.CashFundId}", new { openingBalance = 1 }),
            HttpStatusCode.NotFound,
            "FUND_NOT_FOUND");
        await AssertErrorAsync(
            await manager.GetAsync($"{own.Path}/fund-entries/{otherEntry.Id}"), HttpStatusCode.NotFound, "FUND_ENTRY_NOT_FOUND");
        await AssertErrorAsync(await CancelAsync(manager, own, otherEntry.Id), HttpStatusCode.NotFound, "FUND_ENTRY_NOT_FOUND");
        Assert.Equal(10_000, await BalanceAsync(superAdmin, other, other.CashFundId));
    }

    // Mỗi khu một phiếu theo mã khu đó; khu nhận không biết tiền từ khu nào; huỷ một đầu là huỷ cả hai; bảo trì không chặn
    [Fact]
    public async Task SuperAdminTransfersBetweenPropertiesAndCancelsBothSides()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var from = await NewPropertyAsync(superAdmin, "Khu nguồn");
        var to = await NewPropertyAsync(superAdmin, "Khu nhận");
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, to.Id);
        using var managerScope = manager;
        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/properties/{to.Id}/start-maintenance", new { })).EnsureSuccessStatusCode();

        var outgoing = await CreateAsync(superAdmin, from, Transfer(from.CashFundId, to.CashFundId, 900_000));

        Assert.Equal($"{from.Code}-CQ00001", outgoing.Code);
        Assert.Equal(-900_000, await BalanceAsync(superAdmin, from, from.CashFundId));
        Assert.Equal(900_000, await BalanceAsync(superAdmin, to, to.CashFundId));
        var seenBySuperAdmin = await superAdmin.GetJsonAsync($"{from.Path}/fund-entries/{outgoing.Id}");
        Assert.Equal("Khu nhận", seenBySuperAdmin.GetProperty("counterpartPropertyName").GetString());

        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/properties/{to.Id}/end-maintenance")).EnsureSuccessStatusCode();
        var incoming = Assert.Single((await manager.GetJsonAsync($"{to.Path}/fund-entries")).GetProperty("items").EnumerateArray());
        Assert.Equal($"{to.Code}-CQ00001", incoming.GetProperty("code").GetString());
        var incomingId = incoming.GetProperty("id").GetInt64();
        var seenByManager = await manager.GetJsonAsync($"{to.Path}/fund-entries/{incomingId}");
        Assert.True(seenByManager.GetProperty("isBetweenProperties").GetBoolean());
        Assert.DoesNotContain("Khu nguồn", seenByManager.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain(from.Code, seenByManager.GetRawText(), StringComparison.Ordinal);
        var receiverLogs = (await superAdmin.GetJsonAsync($"{to.Path}/audit-logs")).GetRawText();
        Assert.Contains("CREATE_FUND_ENTRY", receiverLogs, StringComparison.Ordinal);
        Assert.DoesNotContain(outgoing.Code, receiverLogs, StringComparison.Ordinal);
        await AssertErrorAsync(await CancelAsync(manager, to, incomingId), HttpStatusCode.Forbidden, "TRANSFER_BETWEEN_PROPERTIES");

        (await CancelAsync(superAdmin, to, incomingId)).EnsureSuccessStatusCode();

        Assert.Equal(0, await BalanceAsync(superAdmin, from, from.CashFundId));
        Assert.Equal(0, await BalanceAsync(superAdmin, to, to.CashFundId));
        await AssertErrorAsync(await CancelAsync(superAdmin, from, outgoing.Id), HttpStatusCode.Conflict, "FUND_ENTRY_ALREADY_CANCELLED");
    }

    [Fact]
    public async Task OppositeTransfersAtTheSameTimeAllSucceed()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var first = await NewPropertyAsync(superAdmin);
        var second = await NewPropertyAsync(superAdmin);

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(index => index % 2 == 0
            ? SendAsync(superAdmin, first, Transfer(first.CashFundId, second.CashFundId, 3_000))
            : SendAsync(superAdmin, second, Transfer(second.CashFundId, first.CashFundId, 1_000))));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(-10_000, await BalanceAsync(superAdmin, first, first.CashFundId));
        Assert.Equal(10_000, await BalanceAsync(superAdmin, second, second.CashFundId));
    }

    [Fact]
    public async Task OpeningBalanceAndStartDateGuardTheEntries()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await NewPropertyAsync(superAdmin);
        var today = VietnamClock.DateOf(DateTimeOffset.UtcNow);
        var fundPath = $"{property.Path}/funds/{property.CashFundId}";
        var yesterday = VietnamClock.StartOf(today.AddDays(-1)) + TimeSpan.FromHours(9);
        var lateEntry = Receipt(property.CashFundId, 20_000) with { OccurredAt = yesterday };

        // Quỹ mới bắt đầu hôm nay: chưa ghi lùi được, lùi ngày bắt đầu thì được
        await AssertErrorAsync(await SendAsync(superAdmin, property, lateEntry), HttpStatusCode.BadRequest, "INVALID_FUND_ENTRY_TIME");
        (await superAdmin.SendAsync(HttpMethod.Put, fundPath, new { openingBalance = -5_000, startDate = today.AddDays(-3) })).EnsureSuccessStatusCode();
        await CreateAsync(superAdmin, property, lateEntry);

        Assert.Equal(15_000, await BalanceAsync(superAdmin, property, property.CashFundId));
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Put, fundPath, new { openingBalance = 0, startDate = today }),
            HttpStatusCode.BadRequest,
            "INVALID_FUND_START_DATE");

        // Lọc theo ngày Việt Nam, gồm trọn ngày "đến"
        var day = today.AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(1, (await superAdmin.GetJsonAsync($"{property.Path}/fund-entries?from={day}&to={day}")).GetProperty("totalCount").GetInt32());
        Assert.Equal(0, (await superAdmin.GetJsonAsync($"{property.Path}/fund-entries?kind=EXPENSE")).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task AccountNameIsUniqueInPropertyAndRetiredAccountTakesNoMoney()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await NewPropertyAsync(superAdmin);
        var bankId = await AddBankAccountAsync(superAdmin, property, "VCB", openingBalance: 40_000);

        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{property.Path}/funds", new { name = "vcb" }), HttpStatusCode.Conflict, "FUND_NAME_TAKEN");
        (await superAdmin.SendAsync(HttpMethod.Put, $"{property.Path}/funds/{bankId}", new { name = "VCB cũ", isActive = false })).EnsureSuccessStatusCode();

        await AssertErrorAsync(await SendAsync(superAdmin, property, Receipt(bankId, 1_000)), HttpStatusCode.Conflict, "FUND_INACTIVE");

        // Không gửi số dư thì giữ số cũ
        Assert.Equal(40_000, await BalanceAsync(superAdmin, property, bankId));
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static async Task<TestProperty> NewPropertyAsync(ApiTestClient superAdmin, string name = "Khu thử")
    {
        var propertyId = await CreatePropertyAsync(superAdmin, name);
        var code = (await superAdmin.GetJsonAsync($"/api/rental/properties/{propertyId}")).GetProperty("code").GetString()!;
        var cash = Assert.Single((await superAdmin.GetJsonAsync($"/api/rental/properties/{propertyId}/funds")).EnumerateArray());
        return new TestProperty(propertyId, code, cash.GetProperty("id").GetInt64());
    }

    private static async Task<long> AddBankAccountAsync(ApiTestClient client, TestProperty property, string name, long openingBalance) =>
        await ReadIdAsync(await client.SendAsync(
            HttpMethod.Post, $"{property.Path}/funds", new { name, bankName = "Vietcombank", accountNumber = "0071001234", openingBalance }));

    private static EntryBody Receipt(long fundId, long amount) => new(Guid.NewGuid().ToString(), "OTHER_IN", amount, fundId, null, "Bán ve chai", null);

    private static EntryBody Expense(long fundId, long amount) => new(Guid.NewGuid().ToString(), "EXPENSE", amount, fundId, null, "Sửa ống nước", null);

    private static EntryBody Transfer(long fundId, long toFundId, long amount) =>
        new(Guid.NewGuid().ToString(), "FUND_TRANSFER", amount, fundId, toFundId, null, null);

    private static Task<HttpResponseMessage> SendAsync(ApiTestClient client, TestProperty property, EntryBody body) =>
        client.SendAsync(HttpMethod.Post, $"{property.Path}/fund-entries", body);

    private static async Task<(long Id, string Code)> CreateAsync(ApiTestClient client, TestProperty property, EntryBody body) =>
        await ReadReferenceAsync(await SendAsync(client, property, body));

    private static async Task<(long Id, string Code)> ReadReferenceAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, text);
        var body = JsonDocument.Parse(text).RootElement;
        return (body.GetProperty("id").GetInt64(), body.GetProperty("code").GetString()!);
    }

    private static Task<HttpResponseMessage> CancelAsync(ApiTestClient client, TestProperty property, long entryId) =>
        client.SendAsync(HttpMethod.Post, $"{property.Path}/fund-entries/{entryId}/cancel", new { reason = "Ghi nhầm" });

    private static async Task<(long Cash, long Bank)> BalancesAsync(ApiTestClient client, TestProperty property, long bankId) =>
        (await BalanceAsync(client, property, property.CashFundId), await BalanceAsync(client, property, bankId));

    private static async Task<long> BalanceAsync(ApiTestClient client, TestProperty property, long fundId) =>
        (await client.GetJsonAsync($"{property.Path}/funds")).EnumerateArray()
            .Single(fund => fund.GetProperty("id").GetInt64() == fundId)
            .GetProperty("balance").GetInt64();

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(code, await ApiTestClient.ReadErrorCodeAsync(response));
        Assert.Equal(status, response.StatusCode);
    }

    private sealed record TestProperty(long Id, string Code, long CashFundId)
    {
        public string Path => $"/api/rental/properties/{Id}";
    }

    private sealed record EntryBody(
        string IdempotencyKey, string Kind, long Amount, long FundId, long? ToFundId, string? Description, DateTimeOffset? OccurredAt);
}
