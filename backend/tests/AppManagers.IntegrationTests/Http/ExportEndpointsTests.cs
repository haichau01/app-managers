using System.IO.Compression;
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
/// Xuất báo cáo M19 (F29, F33, F43; mục 10) qua HTTP với PostgreSQL thật. JSON là dữ liệu của bản in, cùng nguồn với file
/// Excel; NT07: số trong file khớp màn hình cùng bộ lọc.
/// </summary>
public sealed class ExportEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string ExportsPath = "/api/car-wash/exports";
    private const string FundEntriesPath = "/api/car-wash/fund-entries";
    private const int SummaryTable = 0;
    private const int EntryTable = 1;
    private const int CodeColumn = 1;
    private const int DescriptionColumn = 2;

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public ExportEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static string Period
    {
        get
        {
            var today = VietnamClock.DateOf(DateTimeOffset.UtcNow);
            return $"from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}";
        }
    }

    // NT07, mục 10.2: cuối kỳ ở Tổng hợp khớp M12; phiếu đã huỷ không có; chuyển quỹ ghi "(không tính vào tổng)"
    [Fact]
    public async Task FundReportMatchesTheCashbookAndSkipsCancelledEntries()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 500_000), Transfer(setup, 1_000_000)]));
        var transfer = await CreateFundEntryAsync(owner, new { idempotencyKey = Guid.NewGuid().ToString(), kind = "FUND_TRANSFER", amount = 400_000, fundId = setup.CashFundId, toFundId = setup.AccountId });
        var cancelled = await CreateFundEntryAsync(owner, new { idempotencyKey = Guid.NewGuid().ToString(), kind = "OTHER_IN", amount = 90_000, fundId = setup.CashFundId, description = "Thu nhầm" });
        await owner.SendAsync(HttpMethod.Post, $"{FundEntriesPath}/{cancelled.GetProperty("id").GetInt64()}/cancel", new { reason = "Nhập sai" });

        var document = await owner.GetJsonAsync($"{ExportsPath}/funds?{Period}&format=JSON");
        var balances = await owner.GetJsonAsync($"/api/car-wash/funds/balances?{Period}");

        var sections = document.GetProperty("sections").EnumerateArray().ToList();
        Assert.Equal(["Tiền mặt", "Tài khoản", "Tổng hợp"], sections.Select(section => section.GetProperty("name").GetString()));
        var summary = Table(sections[2], SummaryTable);
        Assert.Equal(Closing(balances, "total"), Rows(summary)[0][4].GetInt64());
        Assert.Equal(Closing(balances, "cash"), Rows(summary)[1][4].GetInt64());
        Assert.Equal(Closing(balances, "bankAccounts"), Rows(summary)[2][4].GetInt64());
        var allEntries = Rows(Table(sections[2], EntryTable));
        Assert.DoesNotContain(allEntries, row => row[CodeColumn].GetString() == cancelled.GetProperty("code").GetString());
        var transferRows = allEntries.Where(row => row[CodeColumn].GetString() == transfer.GetProperty("code").GetString()).ToList();
        Assert.Equal(2, transferRows.Count);
        Assert.All(transferRows, row => Assert.EndsWith("(không tính vào tổng)", row[DescriptionColumn].GetString(), StringComparison.Ordinal));
        Assert.StartsWith("BaoCaoQuy_", document.GetProperty("fileName").GetString(), StringComparison.Ordinal);
    }

    // M19: chỉ phần đã chọn; Excel có đúng sheet đó, tên file theo mục 10.1
    [Fact]
    public async Task FundReportExcelHasOnlyTheChosenParts()
    {
        using var owner = await _sales.SignInOwnerAsync();

        var response = await owner.GetAsync($"{ExportsPath}/funds?{Period}&parts=TOTAL");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("BaoCaoQuy_", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'), StringComparison.Ordinal);
        var workbook = await ReadWorkbookXmlAsync(response);
        Assert.Contains("Tổng hợp", workbook, StringComparison.Ordinal);
        Assert.DoesNotContain("Tiền mặt", workbook, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("parts=")]
    [InlineData("parts=CASH,OTHER")]
    [InlineData("format=PDF")]
    public async Task InvalidFundExportIsRejected(string query)
    {
        using var owner = await _sales.SignInOwnerAsync();

        var response = await owner.GetAsync($"{ExportsPath}/funds?{Period}&{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // F33: dòng tổng khớp M15, M17; bật "Hiện lợi nhuận" thì thêm Giá vốn, Lợi nhuận gộp (mục 10.5)
    [Fact]
    public async Task RevenueExportsMatchTheReportScreens()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));

        var report = await owner.GetJsonAsync($"/api/car-wash/reports/categories?{Period}");
        var withProfit = Table(Section(await owner.GetJsonAsync($"{ExportsPath}/report-categories?{Period}&profit=true&format=JSON")), 0);
        var withoutProfit = Table(Section(await owner.GetJsonAsync($"{ExportsPath}/report-categories?{Period}&format=JSON")), 0);
        var invoices = await owner.GetJsonAsync($"/api/car-wash/reports/products/{setup.OilId}/invoices?{Period}");
        var invoiceExport = Table(Section(await owner.GetJsonAsync($"{ExportsPath}/report-products/{setup.OilId}/invoices?{Period}&format=JSON")), 0);

        Assert.Equal(report.GetProperty("netRevenue").GetInt64(), withProfit.GetProperty("totalRow")[2].GetInt64());
        Assert.Equal(report.GetProperty("grossProfit").GetInt64(), withProfit.GetProperty("totalRow")[4].GetInt64());
        Assert.Equal(["Danh mục", "SL bán", "Doanh thu thuần"], Headers(withoutProfit));
        Assert.Equal(invoices.GetProperty("totals").GetProperty("invoiceCount").GetInt32(), invoiceExport.GetProperty("rows").GetArrayLength());
        Assert.Equal(invoices.GetProperty("totals").GetProperty("netRevenue").GetInt64(), invoiceExport.GetProperty("totalRow")[4].GetInt64());
    }

    // F43, mục 10.6: tổng còn nợ bằng tổng nợ M21; tổng giá trị tồn bằng M23
    [Fact]
    public async Task DebtAndStockExportsMatchTheirScreens()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var customerId = await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, "/api/car-wash/customers", new { name = "Anh Ba", phone = $"0909{Random.Shared.Next(100000, 999999)}" }));
        await CheckoutAsync(owner, new
        {
            order = SampleOrder(Guid.NewGuid().ToString(), setup),
            paymentAttemptId = Guid.NewGuid().ToString(),
            expectedAmountDue = 1_500_000,
            payments = new[] { Cash(setup, 500_000) },
            debtCustomerId = customerId,
        });

        var customers = await owner.GetJsonAsync("/api/car-wash/customers?filter=OWING");
        var debts = Table(Section(await owner.GetJsonAsync($"{ExportsPath}/debts?format=JSON")), 0);
        var stock = await owner.GetJsonAsync("/api/car-wash/stock");
        var stockExport = Table(Section(await owner.GetJsonAsync($"{ExportsPath}/stock?format=JSON")), 0);

        Assert.Equal(customers.GetProperty("totalDebt").GetInt64(), debts.GetProperty("totalRow")[4].GetInt64());
        Assert.Contains(Rows(debts), row => row[0].GetString() == "Anh Ba" && row[4].GetInt64() == 1_000_000);
        Assert.Equal(stock.GetProperty("totalStockValue").GetInt64(), stockExport.GetProperty("totalRow")[5].GetInt64());
        Assert.Equal(stock.GetProperty("totalCount").GetInt32(), stockExport.GetProperty("rows").GetArrayLength());
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static JsonElement Section(JsonElement document) => document.GetProperty("sections")[0];

    private static JsonElement Table(JsonElement section, int index) => section.GetProperty("tables")[index];

    private static List<List<JsonElement>> Rows(JsonElement table) =>
        [.. table.GetProperty("rows").EnumerateArray().Select(row => row.EnumerateArray().ToList())];

    private static List<string?> Headers(JsonElement table) =>
        [.. table.GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("header").GetString())];

    private static long Closing(JsonElement balances, string tab) => balances.GetProperty(tab).GetProperty("closing").GetInt64();

    private static async Task<JsonElement> CreateFundEntryAsync(ApiTestClient owner, object body)
    {
        var response = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    // File xlsx là gói zip; tên các sheet nằm trong xl/workbook.xml
    private static async Task<string> ReadWorkbookXmlAsync(HttpResponseMessage response)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        await using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var entry = archive.GetEntry("xl/workbook.xml") ?? throw new InvalidDataException("File Excel thiếu xl/workbook.xml.");
        using var reader = new StreamReader(await entry.OpenAsync(TestContext.Current.CancellationToken));
        return await reader.ReadToEndAsync(TestContext.Current.CancellationToken);
    }
}
