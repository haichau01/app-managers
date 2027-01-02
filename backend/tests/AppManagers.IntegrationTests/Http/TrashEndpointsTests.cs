using System.Globalization;
using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using CarWash.Application.Trash;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AppManagers.IntegrationTests.Http.SalesTestClient;
using static AppManagers.IntegrationTests.Http.TrashTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Thùng rác rửa xe (F54, mục 4.12, 6.1 quy tắc 23, ví dụ 6.7) qua HTTP với PostgreSQL thật.</summary>
public sealed class TrashEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public TrashEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, _auth, database.ConnectionString);
    }

    private static string Period
    {
        get
        {
            var today = VietnamClock.DateOf(DateTimeOffset.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return $"from={today}&to={today}";
        }
    }

    // Ví dụ 6.7: bán 1.500.000đ, trả 500.000đ, thu nợ 600.000đ. Bảng ảnh hưởng đúng bằng số đổi thật; khôi phục thì về như cũ, làm hai lượt
    [Fact]
    public async Task DeletingAnInvoiceChangesExactlyWhatTheImpactSaid()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var shop = await OpenShopAsync(administrator);
        var untouched = await ReadNumbersAsync(administrator, shop);
        var invoice = await SellOnDebtAsync(administrator, shop);
        await CollectAsync(administrator, shop, 600_000, IdOf(invoice));
        var sold = await ReadNumbersAsync(administrator, shop);

        for (var round = 0; round < 2; round++)
        {
            var impact = await DeleteAndGetImpactAsync(administrator, CarWashTrash, "INVOICE", IdOf(invoice));

            Assert.Equal(untouched, await ReadNumbersAsync(administrator, shop));
            Assert.Equal(-1_500_000, Read(impact.GetProperty("revenue"), "change"));
            var funds = impact.GetProperty("funds").EnumerateArray().Select(fund => Read(fund, "after") - Read(fund, "before")).Order();
            Assert.Equal([-600_000, -500_000], funds);
            Assert.Equal(-400_000, Read(impact.GetProperty("debt"), "after") - Read(impact.GetProperty("debt"), "before"));
            Assert.Equal("11", Assert.Single(impact.GetProperty("stock").EnumerateArray()).GetProperty("after").GetString());
            Assert.Equal(HttpStatusCode.NotFound, (await administrator.GetAsync($"{OrdersPath}/{IdOf(invoice)}")).StatusCode);

            Assert.Equal(HttpStatusCode.NoContent, (await RestoreAsync(administrator, CarWashTrash, CodeOf(invoice))).StatusCode);
            Assert.Equal(sold, await ReadNumbersAsync(administrator, shop));
        }
    }

    // Mỗi loại mục: xoá, khôi phục ra đúng số cũ, rồi xoá hẳn mà không vướng khoá ngoại
    [Fact]
    public async Task EveryKindCanBeDeletedRestoredAndPurged()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var shop = await OpenShopAsync(administrator);
        var setup = shop.Setup;
        var purchase = await CreateStockDocumentAsync(administrator, setup, "PURCHASE", new { productId = setup.OilId, quantity = "2", unitPrice = 100_000 }, setup.AccountId);
        var stocktake = await CreateStockDocumentAsync(administrator, setup, "STOCKTAKE", new { productId = setup.OilId, quantity = "20", bookQuantity = "13" }, fundId: null);
        var sale = await SellOnDebtAsync(administrator, shop);
        var receiptId = await CollectAsync(administrator, shop, 300_000, IdOf(sale));
        var expenseTypeId = await ReadIdAsync(await administrator.SendAsync(HttpMethod.Post, "/api/car-wash/expense-types", new { name = $"Điện {Guid.NewGuid():N}"[..20] }));
        var entryId = await CreateEntryAsync(administrator, new { kind = "OTHER_OUT", fundId = setup.CashFundId, amount = 50_000, expenseTypeId });
        var transferId = await CreateEntryAsync(administrator, new { kind = "FUND_TRANSFER", fundId = setup.CashFundId, toFundId = setup.AccountId, amount = 70_000 });
        var draft = await SaveDraftAsync(administrator, SampleOrder(Guid.NewGuid().ToString(), setup));
        (string Kind, long Id)[] targets =
        [
            ("FUND_ENTRY", transferId), ("FUND_ENTRY", entryId), ("EXPENSE_TYPE", expenseTypeId), ("STOCK_DOCUMENT", stocktake),
            ("STOCK_DOCUMENT", purchase), ("DEBT_RECEIPT", receiptId), ("DRAFT_ORDER", IdOf(draft)), ("PAYMENT_METHOD", setup.TransferMethodId),
            ("INVOICE", IdOf(sale)), ("CUSTOMER", shop.CustomerId),
        ];

        foreach (var (kind, id) in targets)
        {
            var before = await ReadNumbersAsync(administrator, shop);

            var name = (await DeleteAndGetImpactAsync(administrator, CarWashTrash, kind, id)).GetProperty("name").GetString()!;
            await AssertNoContentAsync(await RestoreAsync(administrator, CarWashTrash, name), $"khôi phục {kind}");
            Assert.Equal((kind, before), (kind, await ReadNumbersAsync(administrator, shop)));

            await DeleteAndGetImpactAsync(administrator, CarWashTrash, kind, id);
            var deleted = await ReadNumbersAsync(administrator, shop);
            await AssertNoContentAsync(await PurgeAsync(administrator, CarWashTrash, name), $"xoá hẳn {kind}");
            Assert.Equal((kind, deleted), (kind, await ReadNumbersAsync(administrator, shop)));
            Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(administrator, CarWashTrash, kind, id)).StatusCode);
        }
    }

    // Mục dùng chung: hoá đơn cũ giữ nguyên và vẫn ghi tên, kể cả sau khi xoá hẳn
    [Fact]
    public async Task OldInvoicesKeepTheNamesOfPurgedItems()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(administrator);
        var invoice = await CheckoutAsync(administrator, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Transfer(setup, 1_500_000)]));
        var before = await administrator.GetJsonAsync($"{OrdersPath}/{IdOf(invoice)}");
        var report = await administrator.GetJsonAsync($"/api/car-wash/reports/categories?{Period}");

        // Tài khoản còn số dư, còn hàng hoá trong danh mục: báo việc phải làm trước
        await AssertBlockedAsync(administrator, "FUND", setup.AccountId, "số dư");
        await AssertBlockedAsync(administrator, "CATEGORY", setup.CategoryId, "hàng hoá");
        await CreateEntryAsync(administrator, new { kind = "FUND_TRANSFER", fundId = setup.AccountId, toFundId = setup.CashFundId, amount = 1_500_000 });

        foreach (var (kind, id) in new[]
        {
            ("PRODUCT", setup.OilId), ("PRODUCT", setup.PackageId), ("CATEGORY", setup.CategoryId),
            ("PAYMENT_METHOD", setup.TransferMethodId), ("FUND", setup.AccountId),
        })
        {
            var impact = await DeleteAndGetImpactAsync(administrator, CarWashTrash, kind, id);
            Assert.True(Read(impact, "keptDocumentCount") >= 1, kind);
            Assert.Equal(JsonValueKind.Null, impact.GetProperty("revenue").ValueKind);
            await AssertNoContentAsync(await PurgeAsync(administrator, CarWashTrash, impact.GetProperty("name").GetString()!), kind);
        }

        Assert.Equal(before.GetRawText(), (await administrator.GetJsonAsync($"{OrdersPath}/{IdOf(invoice)}")).GetRawText());
        Assert.Equal(report.GetRawText(), (await administrator.GetJsonAsync($"/api/car-wash/reports/categories?{Period}")).GetRawText());
        Assert.DoesNotContain(
            (await administrator.GetJsonAsync("/api/car-wash/sales/payment-options")).GetProperty("accounts").EnumerateArray(), account => IdOf(account) == setup.AccountId);

        // Kỳ cũ còn tiền qua tài khoản đó nên vẫn hiện, để các quỹ cộng lại bằng tổng
        Assert.Contains(
            (await administrator.GetJsonAsync($"/api/car-wash/funds/balances?{Period}")).GetProperty("funds").EnumerateArray(),
            row => IdOf(row.GetProperty("fund")) == setup.AccountId);
    }

    // Bảng 2.2: chủ tiệm chỉ xoá, khôi phục mục chưa dùng lần nào; thu ngân không vào được
    [Fact]
    public async Task OwnerDeletesOnlyUnusedItems()
    {
        using var owner = await _sales.SignInOwnerAsync();
        using var cashier = await _sales.SignInCashierAsync();
        var setup = await _sales.SetupAsync(owner);
        var unusedId = await CreateProductAsync(owner, setup.CategoryId, "Chưa bán", 10_000);
        var invoice = await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));

        var impact = await DeleteAndGetImpactAsync(owner, CarWashTrash, "PRODUCT", unusedId);

        Assert.False(impact.GetProperty("isUsed").GetBoolean());
        await AssertNoContentAsync(await RestoreAsync(owner, CarWashTrash, "Chưa bán"), "khôi phục");
        Assert.Equal("DELETION_FORBIDDEN", await ApiTestClient.ReadErrorCodeAsync(await PreviewAsync(owner, CarWashTrash, "PRODUCT", setup.OilId)));
        Assert.Equal("DELETION_FORBIDDEN", await ApiTestClient.ReadErrorCodeAsync(await PreviewAsync(owner, CarWashTrash, "INVOICE", IdOf(invoice))));
        Assert.Equal(HttpStatusCode.Forbidden, (await cashier.GetAsync(CarWashTrash)).StatusCode);
    }

    // Dữ liệu đổi sau khi xem bảng ảnh hưởng, hoặc gõ sai tên: không xoá
    [Fact]
    public async Task ChangedDataOrWrongNameDeletesNothing()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var shop = await OpenShopAsync(administrator);
        var invoice = await SellOnDebtAsync(administrator, shop);
        using var impact = JsonDocument.Parse(await (await PreviewAsync(administrator, CarWashTrash, "INVOICE", IdOf(invoice)))
            .Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var fingerprint = impact.RootElement.GetProperty("fingerprint").GetString();

        var wrongName = await SendAsync("HD");
        await CollectAsync(administrator, shop, 100_000, IdOf(invoice));
        var changed = await SendAsync(CodeOf(invoice));

        Assert.Equal("CONFIRMED_NAME_MISMATCH", await ApiTestClient.ReadErrorCodeAsync(wrongName));
        Assert.Equal("IMPACT_CHANGED", await ApiTestClient.ReadErrorCodeAsync(changed));
        Assert.Equal(HttpStatusCode.OK, (await administrator.GetAsync($"{OrdersPath}/{IdOf(invoice)}")).StatusCode);

        Task<HttpResponseMessage> SendAsync(string confirmedName) =>
            administrator.SendAsync(HttpMethod.Post, CarWashTrash, new { kind = "INVOICE", entityId = IdOf(invoice), confirmedName, fingerprint });
    }

    // Một phiếu thu nợ trả hai hoá đơn: chặn tới khi bỏ phiếu. Khôi phục phiếu khi nợ đã trả bằng phiếu khác: chặn
    [Fact]
    public async Task SharedOrReplacedReceiptsAreBlocked()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var shop = await OpenShopAsync(administrator);
        var first = await SellOnDebtAsync(administrator, shop);
        await SellOnDebtAsync(administrator, shop);
        var receiptId = await CollectAsync(administrator, shop, 2_000_000, orderId: null);
        await AssertBlockedAsync(administrator, "INVOICE", IdOf(first), "trả chung");

        var receipt = await DeleteAndGetImpactAsync(administrator, CarWashTrash, "DEBT_RECEIPT", receiptId);
        await CollectAsync(administrator, shop, 1_000_000, IdOf(first));

        var restored = await RestoreAsync(administrator, CarWashTrash, receipt.GetProperty("name").GetString()!);
        Assert.Equal("RESTORE_DEPENDENCY", await ApiTestClient.ReadErrorCodeAsync(restored));
    }

    // Gửi lại lần thanh toán của hoá đơn đang ở Thùng rác: không được thành hoá đơn mới
    [Fact]
    public async Task ResendingTheCheckoutOfADeletedInvoiceCreatesNothing()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var setup = await _sales.SetupAsync(administrator);
        var checkout = Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Transfer(setup, 1_500_000)]);
        var invoice = await CheckoutAsync(administrator, checkout);
        await DeleteAndGetImpactAsync(administrator, CarWashTrash, "INVOICE", IdOf(invoice));

        var resent = await administrator.SendAsync(HttpMethod.Post, CheckoutPath, checkout);

        Assert.Equal("INVOICE_DELETED", await ApiTestClient.ReadErrorCodeAsync(resent));
    }

    // Hết 30 ngày: không khôi phục được, máy chủ xoá hẳn khỏi cơ sở dữ liệu; mục chưa đủ ngày thì còn
    [Fact]
    public async Task ExpiredItemsAreRemovedFromTheDatabase()
    {
        using var administrator = await _sales.SignInAdministratorAsync();
        var shop = await OpenShopAsync(administrator);
        var expired = await SellOnDebtAsync(administrator, shop);
        var recent = await SellOnDebtAsync(administrator, shop);
        await DeleteAndGetImpactAsync(administrator, CarWashTrash, "INVOICE", IdOf(expired));
        await DeleteAndGetImpactAsync(administrator, CarWashTrash, "INVOICE", IdOf(recent));
        var entryId = await FindEntryIdAsync(administrator, CarWashTrash, CodeOf(expired));
        await _auth.QueryAsync(dbContext => dbContext.Database.ExecuteSqlAsync(
            $"UPDATE trash_entries SET deleted_at = deleted_at - interval '30 days' WHERE id = {entryId}", TestContext.Current.CancellationToken));

        Assert.Equal("TRASH_EXPIRED", await ApiTestClient.ReadErrorCodeAsync(await administrator.GetAsync($"{CarWashTrash}/{entryId}/restore-impact")));
        await using (var scope = _app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<TrashService>().PurgeExpiredAsync(TestContext.Current.CancellationToken);
        }

        Assert.Equal(0, await CountOrdersAsync(IdOf(expired)));
        Assert.Equal(1, await CountOrdersAsync(IdOf(recent)));
        await AssertNoContentAsync(await RestoreAsync(administrator, CarWashTrash, CodeOf(recent)), "khôi phục");

        Task<int> CountOrdersAsync(long orderId) => _auth.QueryAsync(dbContext =>
            dbContext.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM orders WHERE id = {orderId}").SingleAsync(TestContext.Current.CancellationToken));
    }

    // Hai máy cùng xoá: kho chỉ cộng một lần
    [Fact]
    public async Task TwoDevicesDeletingAtOncePutStockBackOnce()
    {
        using var first = await _sales.SignInAdministratorAsync();
        using var second = await _sales.SignInAdministratorAsync();
        var shop = await OpenShopAsync(first);
        for (var round = 0; round < 3; round++)
        {
            var before = await ReadNumbersAsync(first, shop);
            var invoice = await SellOnDebtAsync(first, shop);

            var responses = await Task.WhenAll(
                DeleteAsync(first, CarWashTrash, "INVOICE", IdOf(invoice)), DeleteAsync(second, CarWashTrash, "INVOICE", IdOf(invoice)));

            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
            Assert.Equal(before, await ReadNumbersAsync(first, shop));
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    /// <summary>Nhớt theo dõi kho, tồn ban đầu 11 lít; một khách được ghi nợ.</summary>
    private async Task<Shop> OpenShopAsync(ApiTestClient client)
    {
        var setup = await _sales.SetupAsync(client);
        (await client.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{setup.OilId}/start-stock-tracking")).EnsureSuccessStatusCode();
        await CreateStockDocumentAsync(client, setup, "OPENING", new { productId = setup.OilId, quantity = "11", unitPrice = 100_000, bookQuantity = "0" }, fundId: null);
        var customerId = await ReadIdAsync(await client.SendAsync(
            HttpMethod.Post, "/api/car-wash/customers", new { name = $"Khách {Guid.NewGuid():N}"[..20], phone = $"0909{Random.Shared.Next(100000, 999999)}" }));
        return new Shop(setup, customerId);
    }

    private static async Task<JsonElement> SellOnDebtAsync(ApiTestClient client, Shop shop) => await CheckoutAsync(client, new
    {
        order = SampleOrder(Guid.NewGuid().ToString(), shop.Setup),
        paymentAttemptId = Guid.NewGuid().ToString(),
        expectedAmountDue = 1_500_000,
        payments = new[] { Cash(shop.Setup, 500_000) },
        debtCustomerId = shop.CustomerId,
    });

    private static async Task<long> CollectAsync(ApiTestClient client, Shop shop, long amount, long? orderId) => await ReadIdAsync(await EnsureOkAsync(
        await client.SendAsync(HttpMethod.Post, "/api/car-wash/debt-receipts", new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            customerId = shop.CustomerId,
            paymentMethodId = shop.Setup.TransferMethodId,
            fundId = shop.Setup.AccountId,
            received = amount,
            allocationMode = orderId is null ? "OLDEST_FIRST" : "SINGLE_INVOICE",
            orderId,
        })));

    private static async Task<long> CreateStockDocumentAsync(ApiTestClient client, Setup setup, string kind, object line, long? fundId) =>
        await ReadIdAsync(await EnsureOkAsync(await client.SendAsync(
            HttpMethod.Post, "/api/car-wash/stock-documents", new { kind, fundId, idempotencyKey = Guid.NewGuid().ToString(), lines = new[] { line } })));

    private static async Task<long> CreateEntryAsync(ApiTestClient client, object entry)
    {
        var body = JsonSerializer.SerializeToNode(entry)!.AsObject();
        body["idempotencyKey"] = Guid.NewGuid().ToString();
        body["description"] = "Thử";
        body["occurredAt"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        return await ReadIdAsync(await EnsureOkAsync(await client.SendAsync(HttpMethod.Post, "/api/car-wash/fund-entries", body)));
    }

    private static async Task<HttpResponseMessage> EnsureOkAsync(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return response;
    }

    private static async Task AssertNoContentAsync(HttpResponseMessage response, string what) =>
        Assert.True(response.StatusCode == HttpStatusCode.NoContent, $"{what}: {await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)}");

    private static async Task AssertBlockedAsync(ApiTestClient client, string kind, long id, string reasonPart)
    {
        var response = await PreviewAsync(client, CarWashTrash, kind, id);
        var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement;
        Assert.Equal("NOT_DELETABLE", problem.GetProperty("code").GetString());
        Assert.Contains(reasonPart, problem.GetProperty("reason").GetString(), StringComparison.Ordinal);
    }

    private static async Task<Numbers> ReadNumbersAsync(ApiTestClient client, Shop shop)
    {
        var invoices = await client.GetJsonAsync($"{OrdersPath}?tab=INVOICES&{Period}");
        var customer = await client.GetAsync($"/api/car-wash/customers/{shop.CustomerId}");
        var debt = customer.IsSuccessStatusCode
            ? Read(JsonDocument.Parse(await customer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement, "remainingDebt")
            : -1;
        var funds = (await client.GetJsonAsync($"/api/car-wash/funds/balances?{Period}")).GetProperty("funds").EnumerateArray()
            .ToDictionary(row => IdOf(row.GetProperty("fund")), row => Read(row.GetProperty("balance"), "closing"));
        var oil = await client.GetJsonAsync($"/api/car-wash/products/{shop.Setup.OilId}");
        return new Numbers(
            Read(invoices.GetProperty("summary"), "amount"),
            funds[shop.Setup.CashFundId],
            funds[shop.Setup.AccountId],
            debt,
            decimal.Parse(oil.GetProperty("stockQuantity").GetString()!, CultureInfo.InvariantCulture));
    }

    private static string CodeOf(JsonElement invoice) => invoice.GetProperty("invoiceCode").GetString()!;

    private static long IdOf(JsonElement element) => Read(element, "id");

    private static long Read(JsonElement element, string property) => element.GetProperty(property).GetInt64();

    private sealed record Shop(Setup Setup, long CustomerId);

    private sealed record Numbers(long Revenue, long Cash, long Account, long Debt, decimal OilStock);
}
