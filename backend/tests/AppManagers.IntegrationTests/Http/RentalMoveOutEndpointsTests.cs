using System.Globalization;
using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Database;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Trả phòng, trả cọc, huỷ trả phòng (PF10, PF11, PNT05) với PostgreSQL thật. Phòng 2.000.000đ, cọc 2.500.000đ, điện 3.500đ, nước
/// 20.000đ; vào 01/11/2026, trả 10/12/2026.
/// </summary>
public sealed class RentalMoveOutEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string MoveOutDate = "2026-12-10";

    // 2.000.000 × 10 ÷ 31 + 20 × 3.500 + 1 × 20.000 + bồi thường 200.000
    private const long FinalBillTotal = 645_161 + 70_000 + 20_000 + 200_000;

    private readonly RentalTestApp _app = new(database);

    [Fact]
    public async Task DepositPaysTheDebtAndTheRestIsReturnedOnce()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        var november = await CreateNovemberBillAsync(stay);
        const long NovemberTotal = 2_420_000;
        (await stay.PostAsync($"/leases/{stay.LeaseId}/rent-receipts", new
        {
            idempotencyKey = NewKey(), amount = NovemberTotal - 400_000, fundId = stay.CashFundId,
        })).EnsureSuccessStatusCode();
        const long Refund = 2_500_000 - 400_000 - FinalBillTotal;

        var previewResponse = await stay.PostAsync($"/leases/{stay.LeaseId}/move-out/preview", MoveOutBody());
        previewResponse.EnsureSuccessStatusCode();
        using var preview = JsonDocument.Parse(await previewResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(FinalBillTotal, Read(preview.RootElement, "billTotal"));
        Assert.Equal(400_000, Read(preview.RootElement, "previousDebt"));
        Assert.Equal(2_500_000, Read(preview.RootElement, "depositHeld"));
        Assert.Equal(400_000 + FinalBillTotal, Read(preview.RootElement, "depositDeducted"));
        Assert.Equal(Refund, Read(preview.RootElement, "refundAmount"));
        Assert.NotEqual(JsonValueKind.Null, (await stay.GetRoomAsync()).GetProperty("currentLease").ValueKind);

        // Gửi trùng nhiều lần chỉ trả phòng, chi tiền một lần
        var body = MoveOutBody(Refund, stay.CashFundId);
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => stay.MoveOutAsync(body)));

        var finalBillId = Assert.Single((await Task.WhenAll(responses.Select(ReadIdAsync))).Distinct());
        var finalBill = await stay.GetAsync($"/bills/{finalBillId}");
        Assert.True(finalBill.GetProperty("isFinal").GetBoolean());
        Assert.Equal("2026-12", finalBill.GetProperty("period").GetString());
        Assert.Equal((FinalBillTotal, FinalBillTotal, 0), (Read(finalBill, "totalAmount"), Read(finalBill, "depositDeducted"), Read(finalBill, "debtAmount")));
        Assert.Equal(0, Read(await stay.GetAsync($"/bills/{november}"), "debtAmount"));

        // Trừ cọc không có phiếu quỹ: quỹ chỉ có nhận cọc, thu tháng 11 và trả cọc
        Assert.Equal(2_500_000 + NovemberTotal - 400_000 - Refund, await stay.CashBalanceAsync());
        var entries = (await stay.GetAsync("/fund-entries")).GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, entries.Count);
        var refundEntry = Assert.Single(entries, entry => entry.GetProperty("kind").GetString() == "DEPOSIT_OUT");
        Assert.Equal((Refund, "OUT", "Trả cọc phòng 101"), (Read(refundEntry, "amount"), refundEntry.GetProperty("direction").GetString(), refundEntry.GetProperty("description").GetString()));

        var room = await stay.GetRoomAsync();
        Assert.Equal("VACANT", room.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, room.GetProperty("currentLease").ValueKind);
        var past = Assert.Single(room.GetProperty("pastLeases").EnumerateArray());
        Assert.Equal((MoveOutDate, finalBillId, 0, 0), (past.GetProperty("moveOutDate").GetString(), Read(past, "finalBillId"), Read(past, "debtAmount"), Read(past, "depositHeld")));

        await AssertErrorAsync(await stay.MoveOutAsync(MoveOutBody(Refund, stay.CashFundId)), HttpStatusCode.Conflict, "LEASE_ALREADY_ENDED");
        await AssertErrorAsync(
            await stay.PostAsync($"/bills/{finalBillId}/cancel", new { reason = "Thử" }), HttpStatusCode.Conflict, "FINAL_BILL");
        await AssertErrorAsync(
            await stay.PostAsync($"/fund-entries/{await stay.FindEntryIdAsync("DEPOSIT_IN")}/cancel", new { reason = "Thử" }),
            HttpStatusCode.Conflict,
            "DEPOSIT_SETTLED");
    }

    // Cọc không đủ: không chi tiền, khách còn nợ và vẫn thu nợ được sau khi trả phòng
    [Fact]
    public async Task DebtAboveTheDepositStaysWithTheLease()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        const long RemainingDebt = 2_420_000 + FinalBillTotal - 2_500_000;

        // Giá vừa đổi ở máy khác thì số nợ đang thấy không còn đúng
        await AssertErrorAsync(
            await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: RemainingDebt - 1)), HttpStatusCode.Conflict, "MOVE_OUT_AMOUNT_CHANGED");
        var finalBillId = await ReadIdAsync(await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: RemainingDebt)));

        Assert.Equal(2_500_000, await stay.CashBalanceAsync());

        // 17.5 quy tắc 12: Tổng quan như danh sách phòng, chỉ tính khách đang thuê
        Assert.Equal(0, (await stay.GetAsync("/overview")).GetProperty("indebtedRooms").GetArrayLength());
        Assert.Equal(RemainingDebt, Read((await stay.GetRoomAsync()).GetProperty("pastLeases")[0], "debtAmount"));
        var receiptId = await ReadIdAsync(await stay.PostAsync(
            $"/leases/{stay.LeaseId}/rent-receipts", new { idempotencyKey = NewKey(), amount = RemainingDebt, fundId = stay.CashFundId }));
        Assert.Equal(0, Read(await stay.GetAsync($"/bills/{finalBillId}"), "debtAmount"));

        // 17.5 quy tắc 15: hoá đơn cuối đã có phiếu thu thì huỷ phiếu đó trước
        await AssertErrorAsync(await stay.CancelMoveOutAsync(), HttpStatusCode.Conflict, "BILL_HAS_PAYMENTS");
        Assert.Equal(0, Read(await stay.GetAsync($"/bills/{finalBillId}"), "debtAmount"));
        (await stay.PostAsync($"/fund-entries/{receiptId}/cancel", new { reason = "Nhập nhầm" })).EnsureSuccessStatusCode();
        (await stay.CancelMoveOutAsync()).EnsureSuccessStatusCode();
        Assert.Equal(2_420_000, Read((await stay.GetRoomAsync()).GetProperty("currentLease"), "debtAmount"));
    }

    // 17.5 quy tắc 15: huỷ thì mất khoản nợ mà không tạo lại hoá đơn được; huỷ trả phòng rồi thì huỷ được
    [Fact]
    public async Task UnpaidBillOfADepartedTenantCannotBeCancelled()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin, deposit: 0);
        var november = await CreateNovemberBillAsync(stay);
        const long RemainingDebt = 2_000_000 + FinalBillTotal;
        (await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: RemainingDebt))).EnsureSuccessStatusCode();

        Assert.True((await stay.GetAsync($"/bills/{november}")).GetProperty("isLeaseEnded").GetBoolean());
        await AssertErrorAsync(await CancelNovemberAsync(), HttpStatusCode.Conflict, "BILL_OF_ENDED_LEASE");
        Assert.Equal(RemainingDebt, Read((await stay.GetRoomAsync()).GetProperty("pastLeases")[0], "debtAmount"));

        (await stay.CancelMoveOutAsync()).EnsureSuccessStatusCode();
        Assert.False((await stay.GetAsync($"/bills/{november}")).GetProperty("isLeaseEnded").GetBoolean());
        (await CancelNovemberAsync()).EnsureSuccessStatusCode();

        Task<HttpResponseMessage> CancelNovemberAsync() => stay.PostAsync($"/bills/{november}/cancel", new { reason = "Thử" });
    }

    // 17.5 quy tắc 20–23
    [Fact]
    public async Task CancelledMoveOutRestoresTheLeaseAndCanBeDoneAgain()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        const long Refund = 2_500_000 - FinalBillTotal;
        await CreateNovemberBillAsync(stay);
        await PayNovemberAsync(stay);
        var firstBody = MoveOutBody(Refund, stay.CashFundId);
        var firstBillId = await ReadIdAsync(await stay.MoveOutAsync(firstBody));

        await AssertErrorAsync(await stay.CancelMoveOutAsync(), HttpStatusCode.Conflict, "DEPOSIT_REFUND_ACTIVE");
        (await stay.PostAsync($"/fund-entries/{await stay.FindEntryIdAsync("DEPOSIT_OUT")}/cancel", new { reason = "Nhập sai số cuối" })).EnsureSuccessStatusCode();
        await AssertErrorAsync(await stay.CancelMoveOutAsync(" "), HttpStatusCode.BadRequest, "INVALID_NAME");
        Assert.Equal("VACANT", (await stay.GetRoomAsync()).GetProperty("status").GetString());
        (await stay.CancelMoveOutAsync()).EnsureSuccessStatusCode();

        var room = await stay.GetRoomAsync();
        Assert.Equal("OCCUPIED", room.GetProperty("status").GetString());
        Assert.Equal(0, room.GetProperty("pastLeases").GetArrayLength());
        Assert.Equal(2_500_000, Read(room.GetProperty("currentLease"), "depositHeld"));
        Assert.Equal(0, Read(room.GetProperty("currentLease"), "debtAmount"));
        var cancelledBill = await stay.GetAsync($"/bills/{firstBillId}");
        Assert.Equal(("CANCELLED", 0), (cancelledBill.GetProperty("status").GetString(), Read(cancelledBill, "depositDeducted")));

        // Lần gửi cũ tới muộn không trả phòng thêm lần nữa
        await AssertErrorAsync(await stay.MoveOutAsync(firstBody), HttpStatusCode.Conflict, "MOVE_OUT_ALREADY_CANCELLED");
        await AssertErrorAsync(await stay.CancelMoveOutAsync(), HttpStatusCode.Conflict, "MOVE_OUT_ALREADY_CANCELLED");
        (await stay.MoveOutAsync(MoveOutBody(Refund, stay.CashFundId))).EnsureSuccessStatusCode();
    }

    // Mất phản hồi rồi sửa form và bấm lại: không báo thành công khi nội dung đã ghi khác với form
    [Fact]
    public async Task SameKeyWithAnotherFundOrAdjustmentIsRefused()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        await PayNovemberAsync(stay);
        var accountId = await ReadIdAsync(await stay.PostAsync(
            "/funds", new { name = "Vietcombank", bankName = "Vietcombank", accountNumber = "0123456789", openingBalance = 0 }));
        const long Refund = 2_500_000 - FinalBillTotal;
        var key = NewKey();
        await ReadIdAsync(await stay.MoveOutAsync(Body(stay.CashFundId, "Hỏng khoá cửa")));

        await ReadIdAsync(await stay.MoveOutAsync(Body(stay.CashFundId, "Hỏng khoá cửa")));
        await AssertErrorAsync(await stay.MoveOutAsync(Body(accountId, "Hỏng khoá cửa")), HttpStatusCode.Conflict, "IDEMPOTENCY_KEY_REUSED");
        await AssertErrorAsync(await stay.MoveOutAsync(Body(stay.CashFundId, "Vỡ kính")), HttpStatusCode.Conflict, "IDEMPOTENCY_KEY_REUSED");

        object Body(long fundId, string damage) => new
        {
            idempotencyKey = key,
            refundAmount = Refund,
            remainingDebt = 0,
            refundFundId = fundId,
            moveOutDate = MoveOutDate,
            electricity = new { reading = "1370" },
            water = new { reading = "92" },
            adjustments = new[] { new { kind = "ADDITION", description = damage, amount = 200_000 } },
        };
    }

    // Hai việc đều đúng khi đứng một mình; làm cùng lúc thì việc sau phải thấy số nợ mới
    [Fact]
    public async Task CollectingRentWhileMovingOutRecordsOnlyOne()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);

        var responses = await Task.WhenAll(
            stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: 2_420_000 + FinalBillTotal - 2_500_000)),
            stay.PostAsync($"/leases/{stay.LeaseId}/rent-receipts", new { idempotencyKey = NewKey(), amount = 2_420_000, fundId = stay.CashFundId }));

        Assert.Single(responses, response => response.IsSuccessStatusCode);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task MoveOutCannotBeCancelledAfterTheRoomIsLetAgain()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin, deposit: 0);
        (await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: FinalBillTotal))).EnsureSuccessStatusCode();

        await stay.LeaseAsync(MoveOutDate, deposit: 0);

        await AssertErrorAsync(await stay.CancelMoveOutAsync(), HttpStatusCode.Conflict, "ROOM_HAS_NEWER_LEASE");
    }

    [Fact]
    public async Task WrongMoveOutRecordsNothing()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        await PayNovemberAsync(stay);
        const long Refund = 2_500_000 - FinalBillTotal;

        await AssertErrorAsync(
            await stay.MoveOutAsync(MoveOutBody(Refund + 1, stay.CashFundId)), HttpStatusCode.Conflict, "MOVE_OUT_AMOUNT_CHANGED");
        await AssertErrorAsync(await stay.MoveOutAsync(MoveOutBody(Refund)), HttpStatusCode.NotFound, "FUND_NOT_FOUND");
        await AssertErrorAsync(
            await stay.MoveOutAsync(MoveOutBody(0, date: "2026-11-30")), HttpStatusCode.Conflict, "MOVE_OUT_MONTH_BILLED");
        await AssertErrorAsync(await stay.MoveOutAsync(MoveOutBody(0, date: "2026-10-31")), HttpStatusCode.BadRequest, "INVALID_MOVE_OUT_DATE");
        await AssertErrorAsync(
            await stay.MoveOutAsync(MoveOutBody(0, electricity: "1349")), HttpStatusCode.BadRequest, "METER_READING_DECREASED");
        var otherPath = $"/api/rental/properties/{await CreatePropertyAsync(superAdmin)}";
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{otherPath}/leases/{stay.LeaseId}/move-out", MoveOutBody(Refund)),
            HttpStatusCode.NotFound,
            "LEASE_NOT_FOUND");
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{otherPath}/leases/{stay.LeaseId}/move-out/cancel", new { reason = "x" }),
            HttpStatusCode.NotFound,
            "LEASE_NOT_FOUND");

        Assert.Equal("OCCUPIED", (await stay.GetRoomAsync()).GetProperty("status").GetString());
        Assert.Equal(0, (await stay.GetAsync("/bills?period=2026-12")).GetArrayLength());
        Assert.Equal(2_500_000 + 2_420_000, await stay.CashBalanceAsync());
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    // Mục 17.2, 17.8: chỉ cấp cao nhất, và chỉ khi khách đã trả phòng
    [Fact]
    public async Task IdentityPhotosCanBeDeletedOnlyAfterTheTenantLeaves()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        var propertyId = long.Parse(stay.Path.Split('/')[^1], CultureInfo.InvariantCulture);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        using var managerScope = manager;
        var deletePath = $"/api/rental/admin/properties/{propertyId}/tenants/{stay.TenantId}/documents";
        var photoPath = $"{stay.Path}/tenants/{stay.TenantId}/documents/FRONT";
        (await superAdmin.SendBytesAsync(HttpMethod.Put, photoPath, [0xFF, 0xD8, 0xFF, 0xE0])).EnsureSuccessStatusCode();

        await AssertErrorAsync(await superAdmin.SendAsync(HttpMethod.Delete, deletePath), HttpStatusCode.Conflict, "TENANT_IN_ROOM");
        await CreateNovemberBillAsync(stay);
        (await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: 2_420_000 + FinalBillTotal - 2_500_000))).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, (await manager.SendAsync(HttpMethod.Delete, deletePath)).StatusCode);
        (await superAdmin.GetAsync(photoPath)).EnsureSuccessStatusCode();
        (await superAdmin.SendAsync(HttpMethod.Delete, deletePath)).EnsureSuccessStatusCode();
        (await superAdmin.SendAsync(HttpMethod.Delete, deletePath)).EnsureSuccessStatusCode();

        await AssertErrorAsync(await superAdmin.GetAsync(photoPath), HttpStatusCode.NotFound, "DOCUMENT_NOT_FOUND");
        var logs = (await stay.GetAsync("/audit-logs")).GetProperty("items").EnumerateArray();
        Assert.Single(logs, log => log.GetProperty("action").GetString() == "DELETE_TENANT_DOCUMENTS");
    }

    private static string NewKey() => Guid.NewGuid().ToString();

    private static object MoveOutBody(
        long? refundAmount = null, long? refundFundId = null, long remainingDebt = 0, string date = MoveOutDate, string electricity = "1370") => new
    {
        idempotencyKey = NewKey(),
        refundAmount,
        remainingDebt,
        refundFundId,
        moveOutDate = date,
        electricity = new { reading = electricity },
        water = new { reading = "92" },
        adjustments = new[] { new { kind = "ADDITION", description = "Hỏng khoá cửa", amount = 200_000 } },
    };

    private static async Task<Stay> StartStayAsync(ApiTestClient client, long deposit = 2_500_000)
    {
        var propertyId = await CreatePropertyAsync(client);
        var path = $"/api/rental/properties/{propertyId}";
        var roomId = await ReadIdAsync(await CreateRoomAsync(client, propertyId, "101"));
        var tenantId = await ReadIdAsync(await client.SendAsync(HttpMethod.Post, $"{path}/tenants", new { fullName = "Đỗ Thị Mai" }));
        var cashFundId = (await client.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        var stay = new Stay(client, path, roomId, tenantId, cashFundId);

        // Trước khi có hoá đơn tháng 11 thì số cũ là lúc vào; mọi test đều kết thúc ở 1.350 → 1.370 và 91 → 92
        var (electricity, water) = deposit == 0 ? ("1350", "91") : ("1250", "87.5");
        return stay with { LeaseId = await stay.LeaseAsync("2026-11-01", deposit, electricity, water) };
    }

    // 2.000.000 + 100 × 3.500 + 3,5 × 20.000
    private static async Task<long> CreateNovemberBillAsync(Stay stay)
    {
        var response = await stay.PostAsync("/bills", new
        {
            period = "2026-11",
            readings = new[] { new { leaseId = stay.LeaseId, electricity = new { reading = "1350" }, water = new { reading = "91" } } },
        });
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement[0].GetProperty("id").GetInt64();
    }

    private static async Task PayNovemberAsync(Stay stay) =>
        (await stay.PostAsync($"/leases/{stay.LeaseId}/rent-receipts", new { idempotencyKey = NewKey(), amount = 2_420_000, fundId = stay.CashFundId }))
            .EnsureSuccessStatusCode();

    private static long Read(JsonElement element, string property) => element.GetProperty(property).GetInt64();

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(code, await ApiTestClient.ReadErrorCodeAsync(response));
        Assert.Equal(status, response.StatusCode);
    }

    private sealed record Stay(ApiTestClient Client, string Path, long RoomId, long TenantId, long CashFundId)
    {
        public long LeaseId { get; init; }

        public Task<HttpResponseMessage> PostAsync(string path, object body) => Client.SendAsync(HttpMethod.Post, Path + path, body);

        public Task<HttpResponseMessage> MoveOutAsync(object body) => PostAsync($"/leases/{LeaseId}/move-out", body);

        public Task<HttpResponseMessage> CancelMoveOutAsync(string reason = "Nhập sai số cuối") =>
            PostAsync($"/leases/{LeaseId}/move-out/cancel", new { reason });

        public Task<JsonElement> GetAsync(string path) => Client.GetJsonAsync(Path + path);

        public Task<JsonElement> GetRoomAsync() => GetAsync($"/rooms/{RoomId}");

        public async Task<long> CashBalanceAsync() => Read((await GetAsync("/funds"))[0], "balance");

        public async Task<long> FindEntryIdAsync(string kind) =>
            Read((await GetAsync($"/fund-entries?kind={kind}")).GetProperty("items")[0], "id");

        public async Task<long> LeaseAsync(string startDate, long deposit, string electricityReading = "1370", string waterReading = "92") =>
            await ReadIdAsync(await PostAsync($"/rooms/{RoomId}/leases", new
            {
                idempotencyKey = NewKey(),
                mainTenantId = TenantId,
                depositFundId = CashFundId,
                startDate,
                rent = 2_000_000,
                depositAmount = deposit,
                occupantCount = 1,
                vehicleCount = 0,
                electricityReading,
                waterReading,
            }));
    }
}
