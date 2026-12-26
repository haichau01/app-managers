using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Xml.Linq;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Báo cáo tháng, tổng các khu, tổng quan khu (PF07, PF17–PF19, PNT07) với PostgreSQL thật.</summary>
public sealed class RentalReportEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string November = "2026-11";

    // 2.000.000 + 120 × 3.500 + 6,5 × 20.000 + bồi thường 200.000 − bớt 50.000
    private const long NovemberRevenue = 2_000_000 + 420_000 + 130_000 + 150_000;

    private readonly RentalTestApp _app = new(database);
    private readonly DateOnly _today = VietnamClock.DateOf(TimeProvider.System.GetUtcNow());

    private string ThisMonth => _today.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    [Fact]
    public async Task RevenueFollowsTheBillMonthWhileMoneyFollowsItsDay()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await CreateBilledPropertyAsync(superAdmin);
        var receiptId = await ReadIdAsync(await property.CollectAsync(1_000_000));
        (await property.PayExpenseAsync(300_000)).EnsureSuccessStatusCode();
        var cancelledExpense = await ReadIdAsync(await property.PayExpenseAsync(999_000));
        (await property.PostAsync($"/fund-entries/{cancelledExpense}/cancel", new { reason = "Nhập nhầm" })).EnsureSuccessStatusCode();

        var november = await property.GetAsync($"/report?period={November}");
        var revenue = november.GetProperty("revenue");
        Assert.Equal(
            (2_000_000, 420_000, 130_000, 0, 150_000),
            (Read(revenue, "rent"), Read(revenue, "electricity"), Read(revenue, "water"), Read(revenue, "service"), Read(revenue, "other")));
        Assert.Equal((NovemberRevenue, 1), (Read(revenue, "total"), Read(november, "billCount")));
        Assert.Equal((0, 0, NovemberRevenue), (Read(november, "receivedAmount"), Read(november, "expenseAmount"), Read(november, "profit")));
        Assert.Equal(NovemberRevenue - 1_000_000, Read(november, "debtAmount"));
        Assert.Equal(1_500_000, Read(november, "depositHeld"));

        // Tiền cọc vào quỹ tháng này nhưng không phải doanh thu, không phải tiền phòng đã thu
        var thisMonth = await property.GetAsync($"/report?period={ThisMonth}");
        Assert.Equal((0, 0), (Read(thisMonth.GetProperty("revenue"), "total"), Read(thisMonth, "billCount")));
        Assert.Equal((1_000_000, 300_000, -300_000), (Read(thisMonth, "receivedAmount"), Read(thisMonth, "expenseAmount"), Read(thisMonth, "profit")));

        (await property.PostAsync($"/fund-entries/{receiptId}/cancel", new { reason = "Nhập nhầm" })).EnsureSuccessStatusCode();
        (await property.PostAsync($"/bills/{property.BillId}/cancel", new { reason = "Nhập sai số" })).EnsureSuccessStatusCode();
        november = await property.GetAsync($"/report?period={November}");
        Assert.Equal((0, 0, 0), (Read(november.GetProperty("revenue"), "total"), Read(november, "billCount"), Read(november, "debtAmount")));
        Assert.Equal(0, Read(await property.GetAsync($"/report?period={ThisMonth}"), "receivedAmount"));
    }

    // 17.5 quy tắc 14, 25: ghi lùi ngày thì tiền tính vào tháng của ngày nhận
    [Fact]
    public async Task BackdatedReceiptCountsInTheMonthItWasReceived()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await CreateBilledPropertyAsync(superAdmin);
        var lastMonth = new DateOnly(_today.Year, _today.Month, 1).AddDays(-1);
        (await superAdmin.SendAsync(
            HttpMethod.Put, $"{property.Path}/funds/{property.CashFundId}", new { name = "Tiền mặt", openingBalance = 0, startDate = lastMonth })).EnsureSuccessStatusCode();
        var receipt = new
        {
            idempotencyKey = NewKey(), amount = 1_000_000, fundId = property.CashFundId, occurredAt = VietnamClock.StartOf(lastMonth) + TimeSpan.FromHours(9),
        };

        var receiptId = await ReadIdAsync(await property.PostAsync($"/leases/{property.LeaseId}/rent-receipts", receipt));
        Assert.Equal(receiptId, await ReadIdAsync(await property.PostAsync($"/leases/{property.LeaseId}/rent-receipts", receipt)));

        var period = lastMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        Assert.Equal(1_000_000, Read(await property.GetAsync($"/report?period={period}"), "receivedAmount"));
        Assert.Equal(0, Read(await property.GetAsync($"/report?period={ThisMonth}"), "receivedAmount"));
    }

    // 17.5 quy tắc 18, 25: trừ cọc là tiền đã thu; trả cọc thừa không phải chi phí
    [Fact]
    public async Task DeductedDepositCountsAsReceivedAndTheRefundIsNotAnExpense()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await CreateBilledPropertyAsync(superAdmin);
        (await property.CollectAsync(NovemberRevenue)).EnsureSuccessStatusCode();
        // Đủ một tháng 2.000.000 + 10 × 3.500 − bớt 1.000.000
        const long FinalBillTotal = 2_000_000 + 35_000 - 1_000_000;

        (await property.PostAsync($"/leases/{property.LeaseId}/move-out", new
        {
            idempotencyKey = NewKey(),
            moveOutDate = "2026-12-01",
            electricity = new { reading = "1380" },
            water = new { reading = "91.5" },
            adjustments = new[] { new { kind = "DEDUCTION", description = "Bớt", amount = 1_000_000 } },
            refundAmount = 1_500_000 - FinalBillTotal,
            remainingDebt = 0,
            refundFundId = property.CashFundId,
        })).EnsureSuccessStatusCode();

        var report = await property.GetAsync($"/report?period={ThisMonth}");
        Assert.Equal(
            (NovemberRevenue + FinalBillTotal, 0, 0), (Read(report, "receivedAmount"), Read(report, "expenseAmount"), Read(report, "depositHeld")));
        Assert.Equal(FinalBillTotal, Read((await property.GetAsync("/report?period=2026-12")).GetProperty("revenue"), "total"));
    }

    // PNT07
    [Fact]
    public async Task EachPropertyReportsOnlyItsOwnMoney()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var first = await CreateBilledPropertyAsync(superAdmin);
        var second = await CreateBilledPropertyAsync(superAdmin);
        (await first.CollectAsync(1_000_000)).EnsureSuccessStatusCode();
        (await second.PayExpenseAsync(300_000)).EnsureSuccessStatusCode();
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, first.Id);
        using var managerScope = manager;

        foreach (var period in new[] { November, ThisMonth })
        {
            var rows = (await superAdmin.GetJsonAsync($"/api/rental/admin/report?period={period}")).GetProperty("properties").EnumerateArray().ToList();
            foreach (var property in new[] { first, second })
            {
                var own = await property.GetAsync($"/report?period={period}");
                var row = Assert.Single(rows, row => Read(row, "propertyId") == property.Id);
                Assert.Equal(own.GetRawText(), row.GetRawText());
            }
        }

        Assert.Equal((1_000_000, 0), await ReceivedAndExpenseAsync(first));
        Assert.Equal((0, 300_000), await ReceivedAndExpenseAsync(second));
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync($"{first.Path}/report?period={November}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await manager.GetAsync($"{second.Path}/report?period={November}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync($"/api/rental/admin/report?period={November}")).StatusCode);

        var wrongPeriod = await superAdmin.GetAsync($"{first.Path}/report?period=2999-01");
        Assert.Equal("INVALID_BILLING_PERIOD", await ApiTestClient.ReadErrorCodeAsync(wrongPeriod));

        async Task<(long, long)> ReceivedAndExpenseAsync(TestProperty property)
        {
            var report = await property.GetAsync($"/report?period={ThisMonth}");
            return (Read(report, "receivedAmount"), Read(report, "expenseAmount"));
        }
    }

    // PF23: file có cùng số với màn hình, và chỉ có khu được xem
    [Fact]
    public async Task ExcelHasTheSameFiguresAsTheScreen()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await CreateBilledPropertyAsync(superAdmin);
        var code = (await property.GetAsync($"/report?period={November}")).GetProperty("propertyCode").GetString();

        var single = await superAdmin.GetAsync($"{property.Path}/report/excel?period={November}");
        Assert.Equal($"BaoCaoNhaTro_{code}_{November}.xlsx", single.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        var (texts, numbers) = await ReadWorkbookAsync(single);
        Assert.Contains("Tháng 11/2026", texts, StringComparison.Ordinal);
        Assert.DoesNotContain("Tổng", texts, StringComparison.Ordinal);
        long[] expected = [2_000_000, 420_000, 130_000, 0, 150_000, NovemberRevenue, 0, NovemberRevenue, 0, NovemberRevenue, 1_500_000];
        Assert.Equal(expected, numbers);

        await CreateBilledPropertyAsync(superAdmin);
        var properties = (await superAdmin.GetJsonAsync($"/api/rental/admin/report?period={November}")).GetProperty("properties").EnumerateArray().ToList();
        (texts, numbers) = await ReadWorkbookAsync(await superAdmin.GetAsync($"/api/rental/admin/report/excel?period={November}"));
        Assert.Contains("Tổng", texts, StringComparison.Ordinal);
        const int RevenueLine = 5;
        var revenueRow = numbers.Skip(RevenueLine * (properties.Count + 1)).Take(properties.Count + 1);
        var revenues = properties.Select(row => Read(row.GetProperty("revenue"), "total")).ToList();
        Assert.Equal([.. revenues, revenues.Sum()], revenueRow);

        var wrongPeriod = await superAdmin.GetAsync($"{property.Path}/report/excel?period=x");
        Assert.Equal("INVALID_BILLING_PERIOD", await ApiTestClient.ReadErrorCodeAsync(wrongPeriod));
    }

    // Mục 17.3 "Nhắc việc", PF18, PF19
    [Fact]
    public async Task OverviewListsWhatNeedsDoing()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var property = await CreateBilledPropertyAsync(superAdmin, endDate: _today.AddDays(30));
        await LeaseRoomAsync(property, "102", _today.AddDays(31));
        await ReadIdAsync(await CreateRoomAsync(superAdmin, property.Id, "103"));
        (await superAdmin.SendAsync(
            HttpMethod.Post, $"{property.Path}/rooms", new { code = "104", rent = 2_000_000, maxOccupants = 3, isUnderRepair = true })).EnsureSuccessStatusCode();

        var overview = await property.GetAsync("/overview");

        Assert.Equal(ThisMonth, overview.GetProperty("period").GetString());
        Assert.Equal((2, 3), (Read(overview, "occupiedRoomCount"), Read(overview, "rentableRoomCount")));
        Assert.Equal(2, Read(overview, "unreadRoomCount"));
        Assert.Equal(3_000_000, Read(overview, "fundBalance"));
        Assert.Equal(3_000_000, Read(overview.GetProperty("report"), "depositHeld"));
        var indebted = Assert.Single(overview.GetProperty("indebtedRooms").EnumerateArray());
        Assert.Equal(("101", NovemberRevenue), (indebted.GetProperty("roomCode").GetString(), Read(indebted, "debtAmount")));
        Assert.Equal("101", Assert.Single(overview.GetProperty("expiringLeases").EnumerateArray()).GetProperty("roomCode").GetString());
        Assert.Equal("103", Assert.Single(overview.GetProperty("vacantRooms").EnumerateArray()).GetProperty("roomCode").GetString());
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Khu có phòng 101 vào 01/11/2026, cọc 1.500.000đ, một hoá đơn tháng 11 chưa thu.</summary>
    private static async Task<TestProperty> CreateBilledPropertyAsync(ApiTestClient client, DateOnly? endDate = null)
    {
        var id = await CreatePropertyAsync(client);
        var path = $"/api/rental/properties/{id}";
        var property = new TestProperty(client, id, path, Read((await client.GetJsonAsync($"{path}/funds"))[0], "id"));
        property = property with { LeaseId = await LeaseRoomAsync(property, "101", endDate) };
        var response = await property.PostAsync("/bills", new
        {
            period = November,
            readings = new[] { new { leaseId = property.LeaseId, electricity = new { reading = "1370" }, water = new { reading = "91.5" } } },
        });
        response.EnsureSuccessStatusCode();
        using var bills = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        property = property with { BillId = Read(bills.RootElement[0], "id") };
        (await client.SendAsync(HttpMethod.Put, $"{path}/bills/{property.BillId}/adjustments", new
        {
            totalAmount = Read(await client.GetJsonAsync($"{path}/bills/{property.BillId}"), "totalAmount"),
            adjustments = new[]
            {
                new { kind = "ADDITION", description = "Bồi thường", amount = 200_000 },
                new { kind = "DEDUCTION", description = "Bớt", amount = 50_000 },
            },
        })).EnsureSuccessStatusCode();
        return property;
    }

    private static async Task<long> LeaseRoomAsync(TestProperty property, string roomCode, DateOnly? endDate)
    {
        var roomId = await ReadIdAsync(await CreateRoomAsync(property.Client, property.Id, roomCode));
        var tenantId = await ReadIdAsync(await property.PostAsync("/tenants", new { idempotencyKey = Guid.NewGuid().ToString(), fullName = "Khách thử" }));
        return await ReadIdAsync(await property.PostAsync($"/rooms/{roomId}/leases", new
        {
            idempotencyKey = NewKey(),
            mainTenantId = tenantId,
            startDate = "2026-11-01",
            endDate,
            rent = 2_000_000,
            depositAmount = 1_500_000,
            depositFundId = property.CashFundId,
            occupantCount = 1,
            vehicleCount = 0,
            electricityReading = "1250",
            waterReading = "85",
        }));
    }

    /// <summary>Chữ trong file và mọi ô số, từ trái sang phải, từ trên xuống.</summary>
    private static async Task<(string Texts, IReadOnlyList<long> Numbers)> ReadWorkbookAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        await using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var texts = await ReadPartAsync("xl/sharedStrings.xml");
        var cells = (await ReadPartAsync("xl/worksheets/sheet1.xml")).Descendants().Where(element => element.Name.LocalName == "c");
        return (
            texts.Root!.Value,
            [.. cells.Where(cell => cell.Attribute("t")?.Value is null or "n").Select(cell => long.Parse(cell.Value, CultureInfo.InvariantCulture))]);

        async Task<XDocument> ReadPartAsync(string name)
        {
            var entry = archive.GetEntry(name) ?? throw new InvalidDataException($"File Excel thiếu {name}.");
            await using var part = await entry.OpenAsync(TestContext.Current.CancellationToken);
            return await XDocument.LoadAsync(part, LoadOptions.None, TestContext.Current.CancellationToken);
        }
    }

    private static string NewKey() => Guid.NewGuid().ToString();

    private static long Read(JsonElement element, string property) => element.GetProperty(property).GetInt64();

    private sealed record TestProperty(ApiTestClient Client, long Id, string Path, long CashFundId)
    {
        public long LeaseId { get; init; }

        public long BillId { get; init; }

        public Task<JsonElement> GetAsync(string path) => Client.GetJsonAsync(Path + path);

        public Task<HttpResponseMessage> PostAsync(string path, object body) => Client.SendAsync(HttpMethod.Post, Path + path, body);

        public Task<HttpResponseMessage> CollectAsync(long amount) =>
            PostAsync($"/leases/{LeaseId}/rent-receipts", new { idempotencyKey = NewKey(), amount, fundId = CashFundId });

        public Task<HttpResponseMessage> PayExpenseAsync(long amount) =>
            PostAsync("/fund-entries", new { idempotencyKey = NewKey(), kind = "EXPENSE", amount, fundId = CashFundId, description = "Sửa máy bơm" });
    }
}
