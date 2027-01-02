using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Database;
using Microsoft.EntityFrameworkCore;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Chốt chỉ số, hoá đơn tháng, thu tiền (PF03–PF06, PF20) với PostgreSQL thật.</summary>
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

    // Vào giữa tháng: xem trước đúng bằng hoá đơn thật, đủ tiền phòng một tháng, và không ghi gì
    [Fact]
    public async Task PreviewMatchesTheBillAndRecordsNothing()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var body = new { period = November, readings = new[] { Reading(room.LeaseId, "1370", "91.5") } };

        var response = await superAdmin.SendAsync(HttpMethod.Post, $"{path}/bills/preview", body);
        response.EnsureSuccessStatusCode();
        using var preview = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        Assert.Equal(2_550_000, Assert.Single(preview.RootElement.EnumerateArray()).GetProperty("totalAmount").GetInt64());
        Assert.Equal(0, (await superAdmin.GetJsonAsync($"{path}/bills?period={November}")).GetArrayLength());
        Assert.Equal(JsonValueKind.Null, (await SheetRowAsync(superAdmin, path, November, "101")).GetProperty("current").ValueKind);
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

    // 17.5 quy tắc 2, 15: quên tháng 11, đã làm tháng 12; huỷ hoá đơn tháng 12 thì làm bù được, rồi tạo lại tháng 12 với số đã chốt
    [Fact]
    public async Task MissedPeriodCanBeBilledAfterTheLaterBillIsCancelled()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var december = await CreateBillAsync(superAdmin, path, December, Reading(room.LeaseId, "1400", "92"));
        await AssertErrorAsync(
            await CreateBillsAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5")), HttpStatusCode.Conflict, "METER_READING_LOCKED");
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/bills/{december}/cancel", new { reason = "Quên tháng 11" })).EnsureSuccessStatusCode();

        Assert.False((await SheetRowAsync(superAdmin, path, November, "101")).GetProperty("isLocked").GetBoolean());
        var november = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        var newDecember = await CreateBillAsync(superAdmin, path, December, Reading(room.LeaseId, "1400", "92"));

        Assert.Equal(2_550_000, (await superAdmin.GetJsonAsync($"{path}/bills/{november}")).GetProperty("totalAmount").GetInt64());
        Assert.Equal(2_115_000, (await superAdmin.GetJsonAsync($"{path}/bills/{newDecember}")).GetProperty("totalAmount").GetInt64());
    }

    // Máy khác vừa thêm một khoản: lưu cả danh sách từ bản cũ thì mất khoản đó
    [Fact]
    public async Task AdjustmentsFromAnOutdatedBillAreRefused()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var billId = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        (await SetAsync(2_550_000, "Sửa khoá", 200_000)).EnsureSuccessStatusCode();

        await AssertErrorAsync(await SetAsync(2_550_000, "Vỡ kính", 50_000), HttpStatusCode.Conflict, "BILL_CHANGED");

        // Gửi lại đúng lần đã ghi thì vẫn qua
        (await SetAsync(2_550_000, "Sửa khoá", 200_000)).EnsureSuccessStatusCode();
        Assert.Equal(2_750_000, (await superAdmin.GetJsonAsync($"{path}/bills/{billId}")).GetProperty("totalAmount").GetInt64());

        Task<HttpResponseMessage> SetAsync(long totalAmount, string description, long amount) =>
            superAdmin.SendAsync(
                HttpMethod.Put, $"{path}/bills/{billId}/adjustments", new { totalAmount, adjustments = new[] { new { kind = "ADDITION", description, amount } } });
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
        var latestLog = (await superAdmin.GetJsonAsync($"{path}/audit-logs")).GetProperty("items")[0];
        Assert.Equal("Sửa khoá 200.000đ, Bớt -50.000đ", latestLog.GetProperty("newValues").GetProperty("adjustments").GetString());
        await AssertErrorAsync(
            await SetAsync(new { kind = "DEDUCTION", description = "Bớt", amount = 9_000_000 }), HttpStatusCode.BadRequest, "NEGATIVE_BILL_TOTAL");
        await AssertErrorAsync(await SetAsync(new { kind = "RENT", description = "x", amount = 1 }), HttpStatusCode.BadRequest, "INVALID_BILL_ADJUSTMENT");
        (await SetAsync()).EnsureSuccessStatusCode();
        Assert.Equal(2_550_000, (await superAdmin.GetJsonAsync($"{path}/bills/{billId}")).GetProperty("totalAmount").GetInt64());

        async Task<HttpResponseMessage> SetAsync(params object[] adjustments)
        {
            var totalAmount = (await superAdmin.GetJsonAsync($"{path}/bills/{billId}")).GetProperty("totalAmount").GetInt64();
            return await superAdmin.SendAsync(HttpMethod.Put, $"{path}/bills/{billId}/adjustments", new { totalAmount, adjustments });
        }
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

    // PNT04: nợ cũ không cộng vào hoá đơn mới, hiện riêng và được trả trước
    [Fact]
    public async Task RentIsCollectedOldestBillFirst()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var november = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        await ReadIdAsync(await CollectAsync(superAdmin, path, room.LeaseId, 2_000_000));

        // 2.000.000 + 30 × 3.500 + 0,5 × 20.000
        var december = await CreateBillAsync(superAdmin, path, December, Reading(room.LeaseId, "1400", "92"));
        AssertAmounts(await BillAsync(november), paid: 2_000_000, debt: 550_000, previousDebt: 0, leaseDebt: 2_665_000);
        AssertAmounts(await BillAsync(december), paid: 0, debt: 2_115_000, previousDebt: 550_000, leaseDebt: 2_665_000);
        var summary = Assert.Single((await superAdmin.GetJsonAsync($"{path}/rooms")).EnumerateArray()).GetProperty("lease");
        Assert.Equal(2_665_000, summary.GetProperty("debtAmount").GetInt64());

        await AssertErrorAsync(await CollectAsync(superAdmin, path, room.LeaseId, 2_665_001), HttpStatusCode.Conflict, "DEBT_EXCEEDED");
        var receiptId = await ReadIdAsync(await CollectAsync(superAdmin, path, room.LeaseId, 2_665_000));
        AssertAmounts(await BillAsync(november), paid: 2_550_000, debt: 0, previousDebt: 0, leaseDebt: 0);
        AssertAmounts(await BillAsync(december), paid: 2_115_000, debt: 0, previousDebt: 0, leaseDebt: 0);
        var receipt = await superAdmin.GetJsonAsync($"{path}/fund-entries/{receiptId}");
        Assert.Equal("RENT_IN", receipt.GetProperty("kind").GetString());
        Assert.Equal("Thu hoá đơn T11–T12 phòng 101", receipt.GetProperty("description").GetString());
        Assert.Equal(4_665_000, await CashBalanceAsync(superAdmin, path));
        await AssertErrorAsync(await CollectAsync(superAdmin, path, room.LeaseId, 1), HttpStatusCode.Conflict, "DEBT_EXCEEDED");

        // 17.5 quy tắc 15: huỷ phiếu thu thì nợ tăng lại, tiền ra khỏi quỹ
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/fund-entries/{receiptId}/cancel", new { reason = "Nhập nhầm" })).EnsureSuccessStatusCode();
        AssertAmounts(await BillAsync(december), paid: 0, debt: 2_115_000, previousDebt: 550_000, leaseDebt: 2_665_000);
        Assert.Equal(2_000_000, await CashBalanceAsync(superAdmin, path));
        var lease = (await superAdmin.GetJsonAsync(room.RoomPath)).GetProperty("currentLease");
        Assert.Equal(2_665_000, lease.GetProperty("debtAmount").GetInt64());
        Assert.Equal([2_115_000, 550_000], lease.GetProperty("bills").EnumerateArray().Select(bill => bill.GetProperty("debtAmount").GetInt64()));

        Task<JsonElement> BillAsync(long billId) => superAdmin.GetJsonAsync($"{path}/bills/{billId}");
    }

    // Hai người cùng thu một phòng: mã khác nhau nên không phải gửi lại, nhưng tổng không được quá nợ
    [Fact]
    public async Task TwoCollectionsAtOnceCannotExceedTheDebt()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));

        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => CollectAsync(superAdmin, path, room.LeaseId, 2_000_000)));

        Assert.Single(responses, response => response.IsSuccessStatusCode);
        Assert.Equal(2_000_000, await CashBalanceAsync(superAdmin, path));
    }

    // PNT10
    [Fact]
    public async Task SameCollectionSentManyTimesIsRecordedOnce()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var billId = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CollectAsync(superAdmin, path, room.LeaseId, 1_000_000, key)));

        Assert.Single((await Task.WhenAll(responses.Select(ReadIdAsync))).Distinct());
        Assert.Equal(1_550_000, (await superAdmin.GetJsonAsync($"{path}/bills/{billId}")).GetProperty("debtAmount").GetInt64());
        Assert.Equal(1_000_000, await CashBalanceAsync(superAdmin, path));
        await AssertErrorAsync(
            await CollectAsync(superAdmin, path, room.LeaseId, 900_000, key), HttpStatusCode.Conflict, "IDEMPOTENCY_KEY_REUSED");
    }

    [Fact]
    public async Task PaidBillIsCancelledOnlyAfterItsReceipt()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var billId = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        var receiptId = await ReadIdAsync(await CollectAsync(superAdmin, path, room.LeaseId, 2_500_000));

        await AssertErrorAsync(await CancelBillAsync(), HttpStatusCode.Conflict, "BILL_HAS_PAYMENTS");
        await AssertErrorAsync(
            await superAdmin.SendAsync(
                HttpMethod.Put,
                $"{path}/bills/{billId}/adjustments",
                new { adjustments = new[] { new { kind = "DEDUCTION", description = "Bớt", amount = 50_001 } } }),
            HttpStatusCode.Conflict,
            "BILL_TOTAL_BELOW_PAID");
        Assert.Equal(2_550_000, (await superAdmin.GetJsonAsync($"{path}/bills/{billId}")).GetProperty("totalAmount").GetInt64());
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/fund-entries/{receiptId}/cancel", new { reason = "Nhập nhầm" })).EnsureSuccessStatusCode();
        (await CancelBillAsync()).EnsureSuccessStatusCode();

        // Hoá đơn đã huỷ không còn nợ
        AssertAmounts(await superAdmin.GetJsonAsync($"{path}/bills/{billId}"), paid: 0, debt: 0, previousDebt: 0, leaseDebt: 0);

        Task<HttpResponseMessage> CancelBillAsync() =>
            superAdmin.SendAsync(HttpMethod.Post, $"{path}/bills/{billId}/cancel", new { reason = "Nhập sai số" });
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
        await AssertErrorAsync(await CollectAsync(superAdmin, otherPath, room.LeaseId, 1_000), HttpStatusCode.NotFound, "LEASE_NOT_FOUND");
        await AssertErrorAsync(
            await CollectAsync(superAdmin, PathOf(propertyId), room.LeaseId, 1_000, fundId: await CashFundIdAsync(superAdmin, otherPath)),
            HttpStatusCode.NotFound,
            "FUND_NOT_FOUND");
        await AssertErrorAsync(await superAdmin.GetAsync($"{otherPath}/bills/{billId}"), HttpStatusCode.NotFound, "BILL_NOT_FOUND");
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{otherPath}/bills/{billId}/cancel", new { reason = "x" }), HttpStatusCode.NotFound, "BILL_NOT_FOUND");
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Put, $"{otherPath}/bills/{billId}/adjustments", new { adjustments = Array.Empty<object>() }),
            HttpStatusCode.NotFound,
            "BILL_NOT_FOUND");
    }

    // PF26: xoá thì nợ và phiếu thu như chưa có hoá đơn; khôi phục thì về như cũ
    [Fact]
    public async Task DeletedBillTakesItsReceiptsAndRestoringReturnsThem()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var billId = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        await ReadIdAsync(await CollectAsync(superAdmin, path, room.LeaseId, 2_000_000));
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Delete, $"{path}/bills/{billId}?confirmedCode=SAI"), HttpStatusCode.BadRequest, "BILL_CODE_MISMATCH");

        (await DeleteBillAsync(superAdmin, path, billId)).EnsureSuccessStatusCode();

        Assert.Equal(0, await CashBalanceAsync(superAdmin, path));
        Assert.Equal(0, (await superAdmin.GetJsonAsync($"{path}/fund-entries")).GetProperty("items").GetArrayLength());
        Assert.Equal(0, (await superAdmin.GetJsonAsync($"{path}/bills?period={November}")).GetArrayLength());
        Assert.Equal(0, (await superAdmin.GetJsonAsync(room.RoomPath)).GetProperty("currentLease").GetProperty("debtAmount").GetInt64());
        var report = await superAdmin.GetJsonAsync($"{path}/report?period={November}");
        Assert.DoesNotContain("2550000", report.GetRawText(), StringComparison.Ordinal);
        var deleted = Assert.Single(
            (await superAdmin.GetJsonAsync("/api/rental/admin/trash")).GetProperty("bills").EnumerateArray(),
            bill => Read(bill, "id") == billId);
        Assert.Equal(November, deleted.GetProperty("period").GetString());

        for (var attempt = 0; attempt < 2; attempt++)
        {
            (await RestoreBillAsync(superAdmin, path, billId)).EnsureSuccessStatusCode();
        }

        Assert.Equal(2_000_000, await CashBalanceAsync(superAdmin, path));
        AssertAmounts(await superAdmin.GetJsonAsync($"{path}/bills/{billId}"), paid: 2_000_000, debt: 550_000, previousDebt: 0, leaseDebt: 550_000);
        Assert.Contains("2550000", (await superAdmin.GetJsonAsync($"{path}/report?period={November}")).GetRawText(), StringComparison.Ordinal);
    }

    // PF26: các trường hợp không xoá, không khôi phục được
    [Fact]
    public async Task BillIsKeptWhenDeletingOrRestoringWouldBreakOtherBills()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = PathOf(propertyId);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        using var managerScope = manager;
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var november = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        var december = await CreateBillAsync(superAdmin, path, December, Reading(room.LeaseId, "1400", "92"));
        Assert.Equal(HttpStatusCode.Forbidden, (await DeleteBillAsync(manager, path, november)).StatusCode);

        // Một phiếu trả hai tháng
        var receiptId = await ReadIdAsync(await CollectAsync(superAdmin, path, room.LeaseId, 3_000_000));
        await AssertErrorAsync(await DeleteBillAsync(superAdmin, path, december), HttpStatusCode.Conflict, "BILL_SHARES_RECEIPT");
        Assert.Equal(3_000_000, await CashBalanceAsync(superAdmin, path));
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/fund-entries/{receiptId}/cancel", new { reason = "Tách phiếu" })).EnsureSuccessStatusCode();

        // Đã có hoá đơn mới của tháng; rồi chỉ số đã đổi
        (await DeleteBillAsync(superAdmin, path, december)).EnsureSuccessStatusCode();
        var newDecember = await CreateBillAsync(superAdmin, path, December, Reading(room.LeaseId, "1410", "92"));
        await AssertErrorAsync(await RestoreBillAsync(superAdmin, path, december), HttpStatusCode.Conflict, "BILL_PERIOD_TAKEN");
        (await DeleteBillAsync(superAdmin, path, newDecember)).EnsureSuccessStatusCode();
        await AssertErrorAsync(await RestoreBillAsync(superAdmin, path, december), HttpStatusCode.Conflict, "LEASE_CHANGED_SINCE_DELETION");
        (await RestoreBillAsync(superAdmin, path, newDecember)).EnsureSuccessStatusCode();

        // Hết hạn 30 ngày
        (await DeleteBillAsync(superAdmin, path, newDecember)).EnsureSuccessStatusCode();
        await _app.Auth.QueryAsync(dbContext => dbContext.Database.ExecuteSqlAsync(
            $"UPDATE rental.bills SET deleted_at = deleted_at - interval '30 days' WHERE id = {newDecember}", TestContext.Current.CancellationToken));
        Assert.DoesNotContain(
            (await superAdmin.GetJsonAsync("/api/rental/admin/trash")).GetProperty("bills").EnumerateArray(), bill => Read(bill, "id") == newDecember);
        Assert.False((await RestoreBillAsync(superAdmin, path, newDecember)).IsSuccessStatusCode);
    }

    // PF25, PF26: xoá hẳn khu còn hoá đơn, phiếu trong Thùng rác
    [Fact]
    public async Task PropertyWithDeletedBillsCanBeDeletedPermanently()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var code = NewPropertyCode();
        var propertyId = await ReadIdAsync(await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody(code)));
        var path = PathOf(propertyId);
        var room = await LeaseRoomAsync(superAdmin, propertyId, "101", "1250", "85");
        var billId = await CreateBillAsync(superAdmin, path, November, Reading(room.LeaseId, "1370", "91.5"));
        await ReadIdAsync(await CollectAsync(superAdmin, path, room.LeaseId, 2_000_000));
        (await DeleteBillAsync(superAdmin, path, billId)).EnsureSuccessStatusCode();

        await DeletePropertyPermanentlyAsync(superAdmin, propertyId, code);

        Assert.Equal(HttpStatusCode.NotFound, (await superAdmin.GetAsync(path)).StatusCode);
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static async Task<HttpResponseMessage> DeleteBillAsync(ApiTestClient client, string path, long billId)
    {
        var code = (await client.GetJsonAsync($"{path}/bills/{billId}")).GetProperty("code").GetString();
        return await client.SendAsync(HttpMethod.Delete, $"{path}/bills/{billId}?confirmedCode={code}");
    }

    private static Task<HttpResponseMessage> RestoreBillAsync(ApiTestClient client, string path, long billId) =>
        client.SendAsync(HttpMethod.Post, $"{path}/bills/{billId}/restore");

    private static string PathOf(long propertyId) => $"/api/rental/properties/{propertyId}";

    private static async Task<LeasedRoom> LeaseRoomAsync(
        ApiTestClient client, long propertyId, string roomCode, string electricityReading, string waterReading)
    {
        var path = PathOf(propertyId);
        var roomPath = $"{path}/rooms/{await ReadIdAsync(await CreateRoomAsync(client, propertyId, roomCode))}";
        var tenantId = await ReadIdAsync(await client.SendAsync(HttpMethod.Post, $"{path}/tenants", new { idempotencyKey = Guid.NewGuid().ToString(), fullName = "Khách thử" }));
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

    private static async Task<HttpResponseMessage> CollectAsync(
        ApiTestClient client, string path, long leaseId, long amount, string? idempotencyKey = null, long? fundId = null) =>
        await client.SendAsync(HttpMethod.Post, $"{path}/leases/{leaseId}/rent-receipts", new
        {
            idempotencyKey = idempotencyKey ?? Guid.NewGuid().ToString(),
            amount,
            fundId = fundId ?? await CashFundIdAsync(client, path),
        });

    private static async Task<long> CashFundIdAsync(ApiTestClient client, string path) =>
        (await client.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();

    private static async Task<long> CashBalanceAsync(ApiTestClient client, string path) =>
        (await client.GetJsonAsync($"{path}/funds"))[0].GetProperty("balance").GetInt64();

    private static void AssertAmounts(JsonElement bill, long paid, long debt, long previousDebt, long leaseDebt) =>
        Assert.Equal((paid, debt, previousDebt, leaseDebt), (Read(bill, "paidAmount"), Read(bill, "debtAmount"), Read(bill, "previousDebt"), Read(bill, "leaseDebt")));

    private static long Read(JsonElement bill, string property) => bill.GetProperty(property).GetInt64();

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
