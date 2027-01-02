using System.Globalization;
using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Leasing;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Trả phòng, trả cọc, huỷ trả phòng (PF10, PF11, PNT05) với PostgreSQL thật. Phòng 2.000.000đ, cọc 4.000.000đ, điện 3.500đ, nước
/// 20.000đ; vào 01/11/2026, trả 10/12/2026.
/// </summary>
public sealed class RentalMoveOutEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string MoveOutDate = "2026-12-10";
    private const long NovemberTotal = 2_420_000;

    // Đủ một tháng 2.000.000 + 20 × 3.500 + 1 × 20.000 + bồi thường 200.000
    private const long FinalBillTotal = 2_000_000 + 70_000 + 20_000 + 200_000;

    // Cả tháng 12 với cùng chỉ số: 2.000.000 + 20 × 3.500 + 1 × 20.000
    private const long DecemberTotal = 2_090_000;

    private readonly RentalTestApp _app = new(database);

    [Fact]
    public async Task DepositPaysTheDebtAndTheRestIsReturnedOnce()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        var november = await CreateNovemberBillAsync(stay);
        (await stay.PostAsync($"/leases/{stay.LeaseId}/rent-receipts", new
        {
            idempotencyKey = NewKey(), amount = NovemberTotal - 400_000, fundId = stay.CashFundId,
        })).EnsureSuccessStatusCode();
        const long Refund = 4_000_000 - 400_000 - FinalBillTotal;

        var previewResponse = await stay.PostAsync($"/leases/{stay.LeaseId}/move-out/preview", MoveOutBody());
        previewResponse.EnsureSuccessStatusCode();
        using var preview = JsonDocument.Parse(await previewResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(FinalBillTotal, Read(preview.RootElement, "billTotal"));
        Assert.Equal(400_000, Read(preview.RootElement, "previousDebt"));
        Assert.Equal(4_000_000, Read(preview.RootElement, "depositHeld"));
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
        Assert.Equal(4_000_000 + NovemberTotal - 400_000 - Refund, await stay.CashBalanceAsync());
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

    // PF24: xoá mềm phòng giữ nguyên số tháng cũ; phòng đã xoá không mở, không ghi được nữa
    [Fact]
    public async Task SoftDeletingARoomKeepsPastReports()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        var deleteRoomPath = $"/rooms/{stay.RoomId}/soft-delete";
        await CreateNovemberBillAsync(stay);
        await PayAsync(stay, NovemberTotal);
        await AssertErrorAsync(await stay.PostAsync(deleteRoomPath, new { }), HttpStatusCode.Conflict, "ROOM_NOT_SETTLED");
        (await stay.MoveOutAsync(MoveOutBody(4_000_000 - FinalBillTotal, stay.CashFundId))).EnsureSuccessStatusCode();
        var reportBefore = await stay.GetAsync("/report?period=2026-12");

        (await stay.PostAsync(deleteRoomPath, new { })).EnsureSuccessStatusCode();

        Assert.Equal(0, (await stay.GetAsync("/rooms")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await superAdmin.GetAsync($"{stay.Path}/rooms/{stay.RoomId}")).StatusCode);
        await AssertErrorAsync(await stay.CancelMoveOutAsync(), HttpStatusCode.NotFound, "LEASE_NOT_FOUND");
        await AssertErrorAsync(
            await stay.PostAsync($"/fund-entries/{await stay.FindEntryIdAsync("RENT_IN")}/cancel", new { reason = "Thử" }),
            HttpStatusCode.Conflict,
            "FUND_ENTRY_OF_DELETED_ROOM");
        (await CreateRoomAsync(superAdmin, PropertyIdOf(stay), "101")).EnsureSuccessStatusCode();
        Assert.Equal(reportBefore.GetRawText(), (await stay.GetAsync("/report?period=2026-12")).GetRawText());

        // Khôi phục: số phòng đang có phòng khác dùng thì đổi số phòng kia trước
        var restorePath = $"/rooms/{stay.RoomId}/restore";
        var trash = (await superAdmin.GetJsonAsync("/api/rental/admin/trash")).GetProperty("rooms").EnumerateArray();
        Assert.Contains(trash, room => Read(room, "id") == stay.RoomId);
        await AssertErrorAsync(await stay.PostAsync(restorePath, new { }), HttpStatusCode.Conflict, "ROOM_CODE_TAKEN");
        var otherRoomId = Read((await stay.GetAsync("/rooms"))[0], "id");
        (await superAdmin.SendAsync(
            HttpMethod.Put, $"{stay.Path}/rooms/{otherRoomId}", new { code = "102", rent = 2_000_000, maxOccupants = 3, isUnderRepair = false }))
            .EnsureSuccessStatusCode();
        (await stay.PostAsync(restorePath, new { })).EnsureSuccessStatusCode();
        Assert.Equal(1, (await stay.GetRoomAsync()).GetProperty("pastLeases").GetArrayLength());
        await AssertErrorAsync(await stay.PostAsync(restorePath, new { }), HttpStatusCode.NotFound, "ROOM_NOT_FOUND");
    }

    // PF26: cọc đã quyết toán theo các hoá đơn lúc trả phòng, nên không xoá, không khôi phục tới khi huỷ trả phòng
    [Fact]
    public async Task BillsCannotBeDeletedOrRestoredAfterMoveOut()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        var november = await CreateNovemberBillAsync(stay);
        await PayAsync(stay, NovemberTotal);
        var december = await CreateDecemberBillAsync(stay);
        (await DeleteAsync(december)).EnsureSuccessStatusCode();
        (await stay.MoveOutAsync(MoveOutBody(4_000_000 - FinalBillTotal, stay.CashFundId))).EnsureSuccessStatusCode();

        await AssertErrorAsync(await DeleteAsync(november), HttpStatusCode.Conflict, "DELETED_BILL_OF_ENDED_LEASE");
        await AssertErrorAsync(await RestoreAsync(december), HttpStatusCode.Conflict, "DELETED_BILL_OF_ENDED_LEASE");

        (await stay.PostAsync($"/fund-entries/{await stay.FindEntryIdAsync("DEPOSIT_OUT")}/cancel", new { reason = "Nhập sai số cuối" })).EnsureSuccessStatusCode();
        (await stay.CancelMoveOutAsync()).EnsureSuccessStatusCode();
        (await RestoreAsync(december)).EnsureSuccessStatusCode();

        async Task<HttpResponseMessage> DeleteAsync(long billId)
        {
            var code = (await stay.GetAsync($"/bills/{billId}")).GetProperty("code").GetString();
            return await superAdmin.SendAsync(HttpMethod.Delete, $"{stay.Path}/bills/{billId}?confirmedCode={code}");
        }

        Task<HttpResponseMessage> RestoreAsync(long billId) => stay.PostAsync($"/bills/{billId}/restore", new { });
    }

    // PF25: còn người thuê, nợ, cọc, tiền quỹ vẫn xoá được; mất mọi số liệu của khu, khu khác không đổi
    [Fact]
    public async Task DeletingAPropertyRemovesAllItsDataAndNothingElse()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();

        // Khách cũ đã trả phòng, hoá đơn cuối thay hoá đơn tháng và trừ cọc; khách mới đang ở, còn nợ
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        await PayAsync(stay, NovemberTotal);
        await CreateDecemberBillAsync(stay);
        (await stay.MoveOutAsync(MoveOutBody(4_000_000 - FinalBillTotal, stay.CashFundId))).EnsureSuccessStatusCode();
        await stay.LeaseAsync(MoveOutDate, deposit: 1_000_000);
        var propertyId = PropertyIdOf(stay);
        var tenantId = await _app.Auth.QueryAsync(dbContext => dbContext.Set<Tenant>()
            .Where(tenant => tenant.PropertyId == propertyId).Select(tenant => tenant.Id).FirstAsync(TestContext.Current.CancellationToken));
        (await superAdmin.SendBytesAsync(HttpMethod.Put, $"{stay.Path}/tenants/{tenantId}/documents/FRONT", [0xFF, 0xD8, 0xFF, 1]))
            .EnsureSuccessStatusCode();
        var feeId = await ReadIdAsync(await stay.PostAsync("/service-fees", new { name = "Rác", basis = "PER_ROOM", unitPrice = 20_000 }));
        await _app.Auth.QueryAsync(dbContext => dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO rental.lease_occupants (lease_id, tenant_id, created_at) VALUES ({stay.LeaseId}, {tenantId}, now());
            INSERT INTO rental.lease_service_fees (lease_id, service_fee_id, created_at) VALUES ({stay.LeaseId}, {feeId}, now());
            """,
            TestContext.Current.CancellationToken));
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        manager.Dispose();

        // Chuyển quỹ trong khu: hai dòng trỏ vào nhau
        var accountId = await ReadIdAsync(await stay.PostAsync(
            "/funds", new { name = "Vietcombank", bankName = "Vietcombank", accountNumber = "0123456789", openingBalance = 0 }));
        await TransferAsync(accountId);

        var other = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(other);
        await TransferAsync(other.CashFundId);
        var otherBalance = await other.CashBalanceAsync();
        var otherReport = await other.GetAsync("/report?period=2026-11");
        var otherRows = await CountRowsAsync(PropertyIdOf(other));
        var code = (await stay.GetAsync("")).GetProperty("code").GetString()!;
        Assert.DoesNotContain(0, await CountRowsAsync(propertyId));

        var rows = await CountRowsAsync(propertyId);
        var balance = await stay.CashBalanceAsync();
        var report = await stay.GetAsync("/report?period=2026-12");
        var received = await other.FindEntryIdAsync("FUND_TRANSFER");

        // Vào Thùng rác: khu như không còn, nhưng khôi phục thì trở lại đủ
        (await MoveToTrashAsync(superAdmin, propertyId, code.ToLowerInvariant())).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await superAdmin.GetAsync(stay.Path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreateRoomAsync(superAdmin, propertyId, "102")).StatusCode);
        await AssertNotInReportAsync();
        await AssertErrorAsync(
            await other.PostAsync($"/fund-entries/{received}/cancel", new { reason = "Thử" }), HttpStatusCode.Conflict, "COUNTERPART_PROPERTY_DELETED");

        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/trash/{propertyId}/restore")).EnsureSuccessStatusCode();
        Assert.Equal(rows, await CountRowsAsync(propertyId));
        Assert.Equal(balance, await stay.CashBalanceAsync());
        Assert.Equal(report.GetRawText(), (await stay.GetAsync("/report?period=2026-12")).GetRawText());

        await DeletePropertyPermanentlyAsync(superAdmin, propertyId, code);

        Assert.All(await CountRowsAsync(propertyId), count => Assert.Equal(0, count));
        Assert.Equal(HttpStatusCode.NotFound, (await superAdmin.GetAsync(stay.Path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreateRoomAsync(superAdmin, propertyId, "102")).StatusCode);
        await AssertNotInReportAsync();

        Assert.Equal(otherRows, await CountRowsAsync(PropertyIdOf(other)));
        Assert.Equal(otherBalance, await other.CashBalanceAsync());
        Assert.Equal(otherReport.GetRawText(), (await other.GetAsync("/report?period=2026-11")).GetRawText());

        // Phiếu nhận tiền của khu còn lại mở và huỷ được dù đầu kia đã mất
        Assert.Equal(JsonValueKind.Null, (await other.GetAsync($"/fund-entries/{received}")).GetProperty("counterpartCode").ValueKind);
        (await other.PostAsync($"/fund-entries/{received}/cancel", new { reason = "Thử" })).EnsureSuccessStatusCode();

        async Task AssertNotInReportAsync() =>
            Assert.DoesNotContain(
                (await superAdmin.GetJsonAsync("/api/rental/admin/report?period=2026-12")).GetProperty("properties").EnumerateArray(),
                row => Read(row, "propertyId") == propertyId);

        async Task TransferAsync(long toFundId) =>
            (await stay.PostAsync("/fund-entries", new
            {
                idempotencyKey = NewKey(), kind = "FUND_TRANSFER", amount = 100_000, fundId = stay.CashFundId, toFundId, description = "Thử",
            })).EnsureSuccessStatusCode();
    }

    private static long PropertyIdOf(Stay stay) => long.Parse(stay.Path.Split('/')[^1], CultureInfo.InvariantCulture);

    /// <summary>Số dòng của khu ở từng bảng, trừ nhật ký.</summary>
    private Task<List<int>> CountRowsAsync(long propertyId) => _app.Auth.QueryAsync(dbContext => dbContext.Database
        .SqlQuery<int>($"""
            WITH r AS (SELECT id FROM rental.rooms WHERE property_id = {propertyId}),
                l AS (SELECT id FROM rental.leases WHERE room_id IN (SELECT id FROM r)),
                b AS (SELECT id FROM rental.bills WHERE lease_id IN (SELECT id FROM l)),
                t AS (SELECT id FROM rental.tenants WHERE property_id = {propertyId}),
                f AS (SELECT id FROM rental.funds WHERE property_id = {propertyId})
            SELECT count(*)::int AS "Value" FROM rental.properties WHERE id = {propertyId}
            UNION ALL SELECT count(*)::int FROM rental.property_managers WHERE property_id = {propertyId}
            UNION ALL SELECT count(*)::int FROM rental.service_fees WHERE property_id = {propertyId}
            UNION ALL SELECT count(*)::int FROM r
            UNION ALL SELECT count(*)::int FROM l
            UNION ALL SELECT count(*)::int FROM b
            UNION ALL SELECT count(*)::int FROM t
            UNION ALL SELECT count(*)::int FROM f
            UNION ALL SELECT count(*)::int FROM rental.tenant_documents WHERE tenant_id IN (SELECT id FROM t)
            UNION ALL SELECT count(*)::int FROM rental.lease_occupants WHERE lease_id IN (SELECT id FROM l)
            UNION ALL SELECT count(*)::int FROM rental.lease_service_fees WHERE lease_id IN (SELECT id FROM l)
            UNION ALL SELECT count(*)::int FROM rental.meter_readings WHERE room_id IN (SELECT id FROM r)
            UNION ALL SELECT count(*)::int FROM rental.bill_lines WHERE bill_id IN (SELECT id FROM b)
            UNION ALL SELECT count(*)::int FROM rental.bill_allocations WHERE bill_id IN (SELECT id FROM b)
            UNION ALL SELECT count(*)::int FROM rental.deposit_deductions WHERE lease_id IN (SELECT id FROM l)
            UNION ALL SELECT count(*)::int FROM rental.fund_entries WHERE fund_id IN (SELECT id FROM f)
            """)
        .ToListAsync(TestContext.Current.CancellationToken));

    // Cọc không đủ: không chi tiền, khách còn nợ và vẫn thu nợ được sau khi trả phòng
    [Fact]
    public async Task DebtAboveTheDepositStaysWithTheLease()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        const long RemainingDebt = 2_420_000 + FinalBillTotal - 4_000_000;

        // Giá vừa đổi ở máy khác thì số nợ đang thấy không còn đúng
        await AssertErrorAsync(
            await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: RemainingDebt - 1)), HttpStatusCode.Conflict, "MOVE_OUT_AMOUNT_CHANGED");
        var finalBillId = await ReadIdAsync(await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: RemainingDebt)));

        Assert.Equal(4_000_000, await stay.CashBalanceAsync());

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
        const long Refund = 4_000_000 - FinalBillTotal;
        await CreateNovemberBillAsync(stay);
        await PayAsync(stay, NovemberTotal);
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
        Assert.Equal(4_000_000, Read(room.GetProperty("currentLease"), "depositHeld"));
        Assert.Equal(0, Read(room.GetProperty("currentLease"), "debtAmount"));
        var cancelledBill = await stay.GetAsync($"/bills/{firstBillId}");
        Assert.Equal(("CANCELLED", 0), (cancelledBill.GetProperty("status").GetString(), Read(cancelledBill, "depositDeducted")));

        // Lần gửi cũ tới muộn không trả phòng thêm lần nữa
        await AssertErrorAsync(await stay.MoveOutAsync(firstBody), HttpStatusCode.Conflict, "MOVE_OUT_ALREADY_CANCELLED");
        await AssertErrorAsync(await stay.CancelMoveOutAsync(), HttpStatusCode.Conflict, "MOVE_OUT_ALREADY_CANCELLED");
        (await stay.MoveOutAsync(MoveOutBody(Refund, stay.CashFundId))).EnsureSuccessStatusCode();
    }

    // 17.5 quy tắc 17a: tháng đã thu đủ, hoá đơn cuối thay hoá đơn tháng, phần dư trả lại bằng phiếu riêng, không phải chi phí
    [Fact]
    public async Task BilledMonthIsRecalculatedAndTheOverpaidRentIsReturned()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        await PayAsync(stay, NovemberTotal);
        var december = await CreateDecemberBillAsync(stay);
        await PayAsync(stay, DecemberTotal);
        const long Discount = 500_000;
        const long ReducedTotal = DecemberTotal - Discount;
        const long RentRefund = DecemberTotal - ReducedTotal;
        const long Refund = 4_000_000 + RentRefund;

        var previewResponse = await stay.PostAsync($"/leases/{stay.LeaseId}/move-out/preview", MoveOutBody(discount: Discount));
        previewResponse.EnsureSuccessStatusCode();
        using var preview = JsonDocument.Parse(await previewResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(
            (ReducedTotal, DecemberTotal, 0, 0),
            (Read(preview.RootElement, "billTotal"), Read(preview.RootElement, "billPaid"), Read(preview.RootElement, "previousDebt"), Read(preview.RootElement, "depositDeducted")));
        Assert.Equal((RentRefund, Refund), (Read(preview.RootElement, "rentRefund"), Read(preview.RootElement, "refundAmount")));
        Assert.Equal("ACTIVE", (await stay.GetAsync($"/bills/{december}")).GetProperty("status").GetString());

        var body = MoveOutBody(Refund, stay.CashFundId, discount: Discount);
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => stay.MoveOutAsync(body)));
        var finalBillId = Assert.Single((await Task.WhenAll(responses.Select(ReadIdAsync))).Distinct());

        var finalBill = await stay.GetAsync($"/bills/{finalBillId}");
        Assert.Equal((ReducedTotal, ReducedTotal, 0), (Read(finalBill, "totalAmount"), Read(finalBill, "paidAmount"), Read(finalBill, "debtAmount")));
        Assert.Equal("CANCELLED", (await stay.GetAsync($"/bills/{december}")).GetProperty("status").GetString());
        Assert.Equal(NovemberTotal + ReducedTotal, await stay.CashBalanceAsync());
        var refundEntry = Assert.Single((await stay.GetAsync("/fund-entries?kind=RENT_OUT")).GetProperty("items").EnumerateArray());
        Assert.Equal((RentRefund, "Trả lại tiền phòng 101"), (Read(refundEntry, "amount"), refundEntry.GetProperty("description").GetString()));
        var report = await stay.GetAsync("/report?period=2026-12");

        // Phiếu thu ghi lúc chạy test, nên tiền đã thu nằm ở tháng hiện tại chứ không phải kỳ hoá đơn
        var currentReport = await stay.GetAsync($"/report?period={VietnamClock.DateOf(DateTimeOffset.UtcNow).ToString("yyyy-MM", CultureInfo.InvariantCulture)}");
        Assert.Equal((NovemberTotal + ReducedTotal, 0), (Read(currentReport, "receivedAmount"), Read(currentReport, "expenseAmount")));
        Assert.Equal((ReducedTotal, 0), (Read(report.GetProperty("revenue"), "total"), Read(report, "debtAmount")));

        // Quy tắc 21, 22: phiếu trả lại tiền phòng chỉ huỷ cùng lần trả phòng; hoá đơn tháng trở lại như trước
        await AssertErrorAsync(
            await stay.PostAsync($"/fund-entries/{Read(refundEntry, "id")}/cancel", new { reason = "Thử" }), HttpStatusCode.Conflict, "RENT_REFUND_OF_MOVE_OUT");
        (await stay.PostAsync($"/fund-entries/{await stay.FindEntryIdAsync("DEPOSIT_OUT")}/cancel", new { reason = "Nhập sai số cuối" })).EnsureSuccessStatusCode();
        (await stay.CancelMoveOutAsync()).EnsureSuccessStatusCode();

        var restored = await stay.GetAsync($"/bills/{december}");
        Assert.Equal(
            ("ACTIVE", DecemberTotal, 0),
            (restored.GetProperty("status").GetString(), Read(restored, "paidAmount"), Read(restored, "debtAmount")));
        Assert.Equal(JsonValueKind.Null, restored.GetProperty("cancelReason").ValueKind);
        Assert.Equal("CANCELLED", (await stay.GetAsync($"/bills/{finalBillId}")).GetProperty("status").GetString());
        Assert.Equal(4_000_000 + NovemberTotal + DecemberTotal, await stay.CashBalanceAsync());
        (await stay.MoveOutAsync(MoveOutBody(Refund, stay.CashFundId, discount: Discount))).EnsureSuccessStatusCode();
    }

    // Phần đã thu của hoá đơn tháng tính vào hoá đơn cuối, phần thiếu trừ cọc
    [Theory]
    [InlineData(0)]
    [InlineData(500_000)]
    public async Task PaymentsOfTheReplacedBillCountTowardsTheFinalBill(long paid)
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        await PayAsync(stay, NovemberTotal);
        var december = await CreateDecemberBillAsync(stay);
        if (paid > 0)
        {
            await PayAsync(stay, paid);
        }

        var refund = 4_000_000 - (FinalBillTotal - paid);
        var finalBillId = await ReadIdAsync(await stay.MoveOutAsync(MoveOutBody(refund, stay.CashFundId)));

        var finalBill = await stay.GetAsync($"/bills/{finalBillId}");
        Assert.Equal(
            (FinalBillTotal, FinalBillTotal - paid, 0),
            (Read(finalBill, "paidAmount"), Read(finalBill, "depositDeducted"), Read(finalBill, "debtAmount")));
        Assert.Equal(0, (await stay.GetAsync("/fund-entries?kind=RENT_OUT")).GetProperty("items").GetArrayLength());
        Assert.Equal(NovemberTotal + FinalBillTotal, await stay.CashBalanceAsync());

        (await stay.PostAsync($"/fund-entries/{await stay.FindEntryIdAsync("DEPOSIT_OUT")}/cancel", new { reason = "Thử" })).EnsureSuccessStatusCode();
        (await stay.CancelMoveOutAsync()).EnsureSuccessStatusCode();
        Assert.Equal(DecemberTotal - paid, Read(await stay.GetAsync($"/bills/{december}"), "debtAmount"));
    }

    // 17.5 quy tắc 23a
    [Fact]
    public async Task LeaseCreatedByMistakeCanBeDeletedAndCreatedAgain()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        var november = await CreateNovemberBillAsync(stay);

        await AssertErrorAsync(await stay.CancelLeaseAsync(), HttpStatusCode.Conflict, "LEASE_HAS_BILLS");
        (await stay.PostAsync($"/bills/{november}/cancel", new { reason = "Hợp đồng nhầm" })).EnsureSuccessStatusCode();
        await AssertErrorAsync(await stay.CancelLeaseAsync(" "), HttpStatusCode.BadRequest, "INVALID_NAME");
        Assert.Equal(4_000_000, await stay.CashBalanceAsync());
        (await stay.CancelLeaseAsync()).EnsureSuccessStatusCode();

        Assert.Equal(0, await stay.CashBalanceAsync());
        var deposit = Assert.Single((await stay.GetAsync("/fund-entries?kind=DEPOSIT_IN")).GetProperty("items").EnumerateArray());
        Assert.Equal("CANCELLED", deposit.GetProperty("status").GetString());
        var room = await stay.GetRoomAsync();
        Assert.Equal(("VACANT", 0), (room.GetProperty("status").GetString(), room.GetProperty("pastLeases").GetArrayLength()));
        Assert.Equal(0, Read(await stay.GetAsync("/report?period=2026-12"), "depositHeld"));
        var logs = (await stay.GetAsync("/audit-logs")).GetProperty("items").EnumerateArray();
        Assert.Single(logs, log => log.GetProperty("action").GetString() == "CANCEL_LEASE");
        await AssertErrorAsync(await stay.CancelLeaseAsync(), HttpStatusCode.NotFound, "LEASE_NOT_FOUND");
        await AssertErrorAsync(await stay.MoveOutAsync(MoveOutBody(0)), HttpStatusCode.NotFound, "LEASE_NOT_FOUND");

        var newLeaseId = await stay.LeaseAsync("2026-11-01", deposit: 1_000_000);
        Assert.NotEqual(stay.LeaseId, newLeaseId);
        Assert.Equal(1_000_000, await stay.CashBalanceAsync());
    }

    // Hợp đồng của khách sau tạo nhầm rồi xoá thì không còn chặn huỷ trả phòng của khách trước
    [Fact]
    public async Task DeletedLeaseDoesNotBlockCancellingTheEarlierMoveOut()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin, deposit: 0);
        (await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: FinalBillTotal))).EnsureSuccessStatusCode();
        await AssertErrorAsync(await stay.CancelLeaseAsync(), HttpStatusCode.NotFound, "LEASE_NOT_FOUND");

        var mistaken = stay with { LeaseId = await stay.LeaseAsync(MoveOutDate, deposit: 0) };
        (await mistaken.CancelLeaseAsync()).EnsureSuccessStatusCode();

        (await stay.CancelMoveOutAsync()).EnsureSuccessStatusCode();
        Assert.Equal("OCCUPIED", (await stay.GetRoomAsync()).GetProperty("status").GetString());
    }

    // Mất phản hồi rồi sửa form và bấm lại: không báo thành công khi nội dung đã ghi khác với form
    [Fact]
    public async Task SameKeyWithAnotherFundOrAdjustmentIsRefused()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        await PayAsync(stay, NovemberTotal);
        var accountId = await ReadIdAsync(await stay.PostAsync(
            "/funds", new { name = "Vietcombank", bankName = "Vietcombank", accountNumber = "0123456789", openingBalance = 0 }));
        const long Refund = 4_000_000 - FinalBillTotal;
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
            stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: 2_420_000 + FinalBillTotal - 4_000_000)),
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
        await PayAsync(stay, NovemberTotal);
        const long Refund = 4_000_000 - FinalBillTotal;

        await AssertErrorAsync(
            await stay.MoveOutAsync(MoveOutBody(Refund + 1, stay.CashFundId)), HttpStatusCode.Conflict, "MOVE_OUT_AMOUNT_CHANGED");
        await AssertErrorAsync(await stay.MoveOutAsync(MoveOutBody(Refund)), HttpStatusCode.NotFound, "FUND_NOT_FOUND");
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
        Assert.Equal(4_000_000 + 2_420_000, await stay.CashBalanceAsync());
    }

    // 17.5 quy tắc 17a: chỉ hoá đơn của tháng sau ngày trả mới chặn
    [Fact]
    public async Task BillAfterTheMoveOutMonthBlocksTheMoveOut()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var stay = await StartStayAsync(superAdmin);
        await CreateNovemberBillAsync(stay);
        await CreateDecemberBillAsync(stay);

        await AssertErrorAsync(
            await stay.MoveOutAsync(MoveOutBody(0, date: "2026-11-30")), HttpStatusCode.Conflict, "MOVE_OUT_MONTH_BILLED");

        Assert.Equal("OCCUPIED", (await stay.GetRoomAsync()).GetProperty("status").GetString());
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
        (await stay.MoveOutAsync(MoveOutBody(refundAmount: 0, remainingDebt: 2_420_000 + FinalBillTotal - 4_000_000))).EnsureSuccessStatusCode();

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
        long? refundAmount = null,
        long? refundFundId = null,
        long remainingDebt = 0,
        string date = MoveOutDate,
        string electricity = "1370",
        long? discount = null) => new
    {
        idempotencyKey = NewKey(),
        refundAmount,
        remainingDebt,
        refundFundId,
        moveOutDate = date,
        electricity = new { reading = electricity },
        water = new { reading = "92" },
        adjustments = new[]
        {
            discount is { } amount
                ? new { kind = "DEDUCTION", description = "Bớt vì dọn sớm", amount }
                : new { kind = "ADDITION", description = "Hỏng khoá cửa", amount = 200_000L },
        },
    };

    private static async Task<Stay> StartStayAsync(ApiTestClient client, long deposit = 4_000_000)
    {
        var propertyId = await CreatePropertyAsync(client);
        var path = $"/api/rental/properties/{propertyId}";
        var roomId = await ReadIdAsync(await CreateRoomAsync(client, propertyId, "101"));
        var tenantId = await ReadIdAsync(await client.SendAsync(HttpMethod.Post, $"{path}/tenants", new { idempotencyKey = Guid.NewGuid().ToString(), fullName = "Đỗ Thị Mai" }));
        var cashFundId = (await client.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        var stay = new Stay(client, path, roomId, tenantId, cashFundId);

        // Trước khi có hoá đơn tháng 11 thì số cũ là lúc vào; mọi test đều kết thúc ở 1.350 → 1.370 và 91 → 92
        var (electricity, water) = deposit == 0 ? ("1350", "91") : ("1250", "87.5");
        return stay with { LeaseId = await stay.LeaseAsync("2026-11-01", deposit, electricity, water) };
    }

    // 2.000.000 + 100 × 3.500 + 3,5 × 20.000
    private static Task<long> CreateNovemberBillAsync(Stay stay) => CreateBillAsync(stay, "2026-11", "1350", "91");

    private static Task<long> CreateDecemberBillAsync(Stay stay) => CreateBillAsync(stay, "2026-12", "1370", "92");

    private static async Task<long> CreateBillAsync(Stay stay, string period, string electricity, string water)
    {
        var response = await stay.PostAsync("/bills", new
        {
            period,
            readings = new[] { new { leaseId = stay.LeaseId, electricity = new { reading = electricity }, water = new { reading = water } } },
        });
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement[0].GetProperty("id").GetInt64();
    }

    private static async Task PayAsync(Stay stay, long amount) =>
        (await stay.PostAsync($"/leases/{stay.LeaseId}/rent-receipts", new { idempotencyKey = NewKey(), amount, fundId = stay.CashFundId }))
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

        public Task<HttpResponseMessage> CancelLeaseAsync(string reason = "Chọn nhầm phòng") => PostAsync($"/leases/{LeaseId}/cancel", new { reason });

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
