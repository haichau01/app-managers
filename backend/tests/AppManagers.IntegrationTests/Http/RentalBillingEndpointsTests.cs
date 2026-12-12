using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Database;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Chốt chỉ số, hoá đơn tháng (PF03, PF04, PF20) với PostgreSQL thật.</summary>
public sealed class RentalBillingEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string November = "2026-11";
    private const string December = "2026-12";

    private readonly RentalTestApp _app = new(database);

    // Gửi lại hoặc bấm hai máy cùng lúc chỉ ra một hoá đơn mỗi phòng
    [Fact]
    public async Task BillsOfTheWholePropertyAreCreatedOnce()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        using var managerScope = manager;
        var path = PathOf(propertyId);
        var first = await LeaseRoomAsync(manager, propertyId, "101", "1250", "85");
        var second = await LeaseRoomAsync(manager, propertyId, "102", "100", "10");
        object[] readings = [Reading(second.LeaseId, "150", "12"), Reading(first.LeaseId, "1370", "91.5")];

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CreateBillsAsync(manager, path, November, readings)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var bills = (await manager.GetJsonAsync($"{path}/bills?period={November}")).EnumerateArray().ToList();
        Assert.Equal(["101", "102"], bills.Select(bill => bill.GetProperty("roomCode").GetString()));
        Assert.EndsWith("-HD00001", bills[0].GetProperty("code").GetString(), StringComparison.Ordinal);
        Assert.EndsWith("-HD00002", bills[1].GetProperty("code").GetString(), StringComparison.Ordinal);

        // 2.000.000 + 120 × 3.500 + 6,5 × 20.000
        var detail = await manager.GetJsonAsync($"{path}/bills/{bills[0].GetProperty("id").GetInt64()}");
        Assert.Equal(2_550_000, detail.GetProperty("totalAmount").GetInt64());
        Assert.Equal(["RENT", "ELECTRICITY", "WATER"], detail.GetProperty("lines").EnumerateArray().Select(line => line.GetProperty("kind").GetString()));
        Assert.Equal("6.5", detail.GetProperty("lines")[2].GetProperty("quantity").GetString());

        // Hoá đơn là doanh thu, chưa phải tiền vào quỹ
        Assert.Equal(0, (await manager.GetJsonAsync($"{path}/fund-entries")).GetProperty("items").GetArrayLength());
        var lease = (await manager.GetJsonAsync(first.RoomPath)).GetProperty("currentLease");
        Assert.Equal("120", lease.GetProperty("latestReading").GetProperty("electricityUsage").GetString());
        Assert.Equal("1250", lease.GetProperty("moveInReading").GetProperty("electricityReading").GetString());
        Assert.Equal(November, Assert.Single(lease.GetProperty("bills").EnumerateArray()).GetProperty("period").GetString());
    }

    [Fact]
    public async Task OneWrongRoomRecordsNothing()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var first = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var second = await LeaseRoomAsync(superAdmin, propertyId, "102", "9950", "10");

        var decreased = await CreateBillsAsync(
            superAdmin, path, November, Reading(first.LeaseId, "1370", "91.5"), Reading(second.LeaseId, "35", "12"));
        await AssertErrorAsync(decreased, HttpStatusCode.BadRequest, "METER_READING_DECREASED");
        Assert.Equal(0, (await superAdmin.GetJsonAsync($"{path}/bills?period={November}")).GetArrayLength());
        Assert.Equal(JsonValueKind.Null, (await SheetRowAsync(superAdmin, path, November, "101")).GetProperty("current").ValueKind);

        // PNT03: ghi thay đồng hồ thì qua
        var replaced = new
        {
            leaseId = second.LeaseId,
            electricity = new { reading = "35", oldMeterFinal = "9990", newMeterStart = "0" },
            water = new { reading = "12" },
        };
        await CreateBillAsync(superAdmin, path, November, replaced);
        Assert.Equal(
            "9990",
            (await SheetRowAsync(superAdmin, path, November, "102")).GetProperty("current").GetProperty("electricity").GetProperty("oldMeterFinal").GetString());

        await AssertErrorAsync(await CreateBillsAsync(superAdmin, path, November), HttpStatusCode.NotFound, "LEASE_NOT_FOUND");
        await AssertErrorAsync(
            await CreateBillsAsync(superAdmin, path, "2026-10", Reading(first.LeaseId, "1370", "91.5")), HttpStatusCode.NotFound, "LEASE_NOT_FOUND");
        await AssertErrorAsync(await superAdmin.GetAsync($"{path}/meter-sheet?period=2999-01"), HttpStatusCode.BadRequest, "INVALID_BILLING_PERIOD");
    }

    // 17.5 quy tắc 3, 15: đổi giá không đổi hoá đơn cũ; huỷ thì sửa chỉ số, tạo lại được; hoá đơn huỷ còn để tra cứu
    [Fact]
    public async Task CancelledBillCanBeCreatedAgainWithTheNewPrice()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var billId = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        await AssertErrorAsync(
            await CreateBillsAsync(superAdmin, path, November, Reading(room.LeaseId, "1380", "91.5")), HttpStatusCode.Conflict, "METER_READING_LOCKED");

        (await superAdmin.SendAsync(HttpMethod.Put, path, new
        {
            name = "Khu thử", address = "12 Lê Lợi", electricityPrice = 4_000, waterPricing = "PER_CUBIC_METER", waterPrice = 20_000,
        })).EnsureSuccessStatusCode();
        Assert.Equal(2_550_000, (await superAdmin.GetJsonAsync($"{path}/bills/{billId}")).GetProperty("totalAmount").GetInt64());

        await AssertErrorAsync(await CancelAsync(" "), HttpStatusCode.BadRequest, "INVALID_NAME");
        (await CancelAsync("Nhập sai số")).EnsureSuccessStatusCode();
        await AssertErrorAsync(await CancelAsync("Lần nữa"), HttpStatusCode.Conflict, "BILL_ALREADY_CANCELLED");
        var newBillId = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1360", "91.5"));

        // 2.000.000 + 110 × 4.000 + 6,5 × 20.000
        Assert.NotEqual(billId, newBillId);
        Assert.Equal(2_570_000, (await superAdmin.GetJsonAsync($"{path}/bills/{newBillId}")).GetProperty("totalAmount").GetInt64());
        var cancelled = await superAdmin.GetJsonAsync($"{path}/bills/{billId}");
        Assert.Equal("CANCELLED", cancelled.GetProperty("status").GetString());
        Assert.Equal("Nhập sai số", cancelled.GetProperty("cancelReason").GetString());
        Assert.Equal(2, (await superAdmin.GetJsonAsync($"{path}/bills?period={November}")).GetArrayLength());
        Assert.Equal(1, (await superAdmin.GetJsonAsync(room.RoomPath)).GetProperty("currentLease").GetProperty("bills").GetArrayLength());

        Task<HttpResponseMessage> CancelAsync(string reason) =>
            superAdmin.SendAsync(HttpMethod.Post, $"{path}/bills/{billId}/cancel", new { reason });
    }

    // Số kỳ này là số cũ của kỳ sau
    [Fact]
    public async Task ReadingUsedByALaterPeriodCannotChange()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var november = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        await CreateBillAsync(superAdmin, path, December, Reading(room.LeaseId, "1400", "92"));

        var row = await SheetRowAsync(superAdmin, path, December, "101");
        Assert.Equal("1370", row.GetProperty("previous").GetProperty("electricityReading").GetString());
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/bills/{november}/cancel", new { reason = "Thử" })).EnsureSuccessStatusCode();

        Assert.True((await SheetRowAsync(superAdmin, path, November, "101")).GetProperty("isLocked").GetBoolean());
        await AssertErrorAsync(
            await CreateBillsAsync(superAdmin, path, November, Reading(room.LeaseId, "1380", "91.5")), HttpStatusCode.Conflict, "METER_READING_LOCKED");
        await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
    }

    [Fact]
    public async Task AdjustmentsAreReplacedAsAWhole()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var billId = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));

        for (var attempt = 0; attempt < 2; attempt++)
        {
            (await SetAsync(
                new { kind = "ADDITION", description = "Sửa khoá", amount = 200_000 },
                new { kind = "DEDUCTION", description = "Bớt", amount = 50_000 })).EnsureSuccessStatusCode();
        }

        var bill = await superAdmin.GetJsonAsync($"{path}/bills/{billId}");
        Assert.Equal(2_700_000, bill.GetProperty("totalAmount").GetInt64());
        Assert.Equal(5, bill.GetProperty("lines").GetArrayLength());
        await AssertErrorAsync(
            await SetAsync(new { kind = "DEDUCTION", description = "Bớt", amount = 9_000_000 }), HttpStatusCode.BadRequest, "NEGATIVE_BILL_TOTAL");
        await AssertErrorAsync(await SetAsync(new { kind = "RENT", description = "x", amount = 1 }), HttpStatusCode.BadRequest, "INVALID_BILL_ADJUSTMENT");
        (await SetAsync()).EnsureSuccessStatusCode();
        Assert.Equal(2_550_000, (await superAdmin.GetJsonAsync($"{path}/bills/{billId}")).GetProperty("totalAmount").GetInt64());

        Task<HttpResponseMessage> SetAsync(params object[] adjustments) =>
            superAdmin.SendAsync(HttpMethod.Put, $"{path}/bills/{billId}/adjustments", new { adjustments });
    }

    [Fact]
    public async Task BilledLeaseKeepsItsStartAndMoveInReading()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));

        await AssertErrorAsync(await UpdateAsync("2026-11-02", "1250"), HttpStatusCode.Conflict, "LEASE_ALREADY_BILLED");
        await AssertErrorAsync(await UpdateAsync("2026-11-01", "1251"), HttpStatusCode.Conflict, "LEASE_ALREADY_BILLED");
        (await UpdateAsync("2026-11-01", "1250")).EnsureSuccessStatusCode();
        Assert.Equal(2_100_000, (await superAdmin.GetJsonAsync(room.RoomPath)).GetProperty("currentLease").GetProperty("rent").GetInt64());

        Task<HttpResponseMessage> UpdateAsync(string startDate, string electricityReading) =>
            superAdmin.SendAsync(
                HttpMethod.Put, $"{path}/leases/{room.LeaseId}", LeaseBody(room.TenantId, startDate, electricityReading, "85", rent: 2_100_000));
    }

    // Mục 17.2: hợp đồng, hoá đơn của khu khác như không có
    [Fact]
    public async Task BillsStayInsideTheirProperty()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var otherPath = PathOf(await CreatePropertyAsync(superAdmin));
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var billId = await CreateBillAsync(superAdmin, PathOf(propertyId), November, Reading(room.LeaseId, "1370", "91.5"));

        await AssertErrorAsync(
            await CreateBillsAsync(superAdmin, otherPath, November, Reading(room.LeaseId, "1370", "91.5")), HttpStatusCode.NotFound, "LEASE_NOT_FOUND");
        await AssertErrorAsync(await superAdmin.GetAsync($"{otherPath}/bills/{billId}"), HttpStatusCode.NotFound, "BILL_NOT_FOUND");
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{otherPath}/bills/{billId}/cancel", new { reason = "x" }), HttpStatusCode.NotFound, "BILL_NOT_FOUND");
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Put, $"{otherPath}/bills/{billId}/adjustments", new { adjustments = Array.Empty<object>() }),
            HttpStatusCode.NotFound,
            "BILL_NOT_FOUND");
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static string PathOf(long propertyId) => $"/api/rental/properties/{propertyId}";

    private static async Task<LeasedRoom> LeaseRoomAsync(
        ApiTestClient client, long propertyId, string roomCode, string electricityReading, string waterReading)
    {
        var path = PathOf(propertyId);
        var roomPath = $"{path}/rooms/{await ReadIdAsync(await CreateRoomAsync(client, propertyId, roomCode))}";
        var tenantId = await ReadIdAsync(await client.SendAsync(HttpMethod.Post, $"{path}/tenants", new { fullName = "Khách thử" }));
        var leaseId = await ReadIdAsync(await client.SendAsync(
            HttpMethod.Post, $"{roomPath}/leases", LeaseBody(tenantId, "2026-11-01", electricityReading, waterReading)));
        return new LeasedRoom(roomPath, leaseId, tenantId);
    }

    private static object LeaseBody(long mainTenantId, string startDate, string electricityReading, string waterReading, long rent = 2_000_000) => new
    {
        idempotencyKey = Guid.NewGuid().ToString(),
        mainTenantId,
        startDate,
        rent,
        depositAmount = 0,
        occupantCount = 1,
        vehicleCount = 0,
        electricityReading,
        waterReading,
    };

    private static object Reading(long leaseId, string electricity, string water) =>
        new { leaseId, electricity = new { reading = electricity }, water = new { reading = water } };

    private static Task<HttpResponseMessage> CreateBillsAsync(ApiTestClient client, string path, string period, params object[] readings) =>
        client.SendAsync(HttpMethod.Post, $"{path}/bills", new { period, readings });

    private static async Task<long> CreateBillAsync(ApiTestClient client, string path, string period, object reading)
    {
        var response = await CreateBillsAsync(client, path, period, reading);
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return Assert.Single(body.RootElement.EnumerateArray()).GetProperty("id").GetInt64();
    }

    private static async Task<JsonElement> SheetRowAsync(ApiTestClient client, string path, string period, string roomCode) =>
        (await client.GetJsonAsync($"{path}/meter-sheet?period={period}")).GetProperty("rows").EnumerateArray()
            .Single(row => row.GetProperty("roomCode").GetString() == roomCode);

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(code, await ApiTestClient.ReadErrorCodeAsync(response));
        Assert.Equal(status, response.StatusCode);
    }

    private sealed record LeasedRoom(string RoomPath, long LeaseId, long TenantId);
}
