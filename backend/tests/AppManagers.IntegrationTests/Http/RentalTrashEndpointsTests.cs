using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Database;
using Microsoft.EntityFrameworkCore;
using static AppManagers.IntegrationTests.Http.RentalTestApp;
using static AppManagers.IntegrationTests.Http.TrashTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Thùng rác của khu (PF26, mục 4.12, 17.9) với PostgreSQL thật.</summary>
public sealed class RentalTrashEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string November = "2026-11";
    private const string December = "2026-12";

    // 2.000.000 + 120 × 3.500 + 6,5 × 20.000; 2.000.000 + 30 × 3.500 + 0,5 × 20.000
    private const long NovemberTotal = 2_550_000;
    private const long DecemberTotal = 2_115_000;

    private readonly RentalTestApp _app = new(database);

    // Xoá phòng là mất hợp đồng, hoá đơn, phiếu thu, cọc, khách chỉ ở phòng đó; đúng như bảng ảnh hưởng. Khôi phục thì đủ lại
    [Fact]
    public async Task DeletingARoomTakesAllItsDataAndRestoringReturnsIt()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var room = await LeaseAsync(superAdmin);
        await BillAsync(room, November, "1370", "91.5");
        await PayAsync(room, 2_000_000);
        var before = await ReadAsync(room);

        var impact = await DeleteAndGetImpactAsync(superAdmin, room.Trash, "ROOM", room.RoomId);

        Assert.True(impact.GetProperty("isOccupied").GetBoolean());
        Assert.Equal((-NovemberTotal, November), (Read(impact.GetProperty("revenue"), "change"), impact.GetProperty("revenue").GetProperty("fromMonth").GetString()));
        var cash = Assert.Single(impact.GetProperty("funds").EnumerateArray());
        Assert.Equal((3_000_000, 0), (Read(cash, "before"), Read(cash, "after")));
        Assert.Equal((NovemberTotal - 2_000_000, 0), (Read(impact.GetProperty("debt"), "before"), Read(impact.GetProperty("debt"), "after")));
        var rows = impact.GetProperty("rows").EnumerateArray().ToDictionary(row => row.GetProperty("type").GetString()!, row => Read(row, "count"));
        Assert.Equal((1, 1, 2, 1, 1), (rows["rooms"], rows["leases"], rows["fund_entries"], rows["bills"], rows["tenants"]));
        Assert.Equal((0, 0, 0, 0), await CountsAsync(room));
        Assert.Equal(0, await CashAsync(room));

        // Số phòng dùng lại được; khi đó phải đổi số phòng kia mới khôi phục được
        var otherRoomId = await ReadIdAsync(await CreateRoomAsync(superAdmin, room.PropertyId, "101"));
        Assert.Equal("ROOM_CODE_TAKEN", await ApiTestClient.ReadErrorCodeAsync(await RestoreAsync(superAdmin, room.Trash, "101")));
        await DeleteAndGetImpactAsync(superAdmin, room.Trash, "ROOM", otherRoomId);
        await EnsureAsync(await PurgeAsync(superAdmin, room.Trash, "101"));

        await EnsureAsync(await RestoreAsync(superAdmin, room.Trash, "101"));
        Assert.Equal(before, await ReadAsync(room));
    }

    // Mỗi loại mục: xoá, khôi phục ra đúng như cũ, rồi xoá hẳn mà không vướng khoá ngoại
    [Fact]
    public async Task EveryKindCanBeDeletedRestoredAndPurged()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var room = await LeaseAsync(superAdmin);
        var bill = await BillAsync(room, November, "1370", "91.5");
        var rentId = await PayAsync(room, 1_000_000);
        var accountId = await ReadIdAsync(await superAdmin.SendAsync(
            HttpMethod.Post, $"{room.Path}/funds", new { name = "VCB", bankName = "Vietcombank", accountNumber = "0123", openingBalance = 0 }));
        var expenseId = await CreateEntryAsync(room, "EXPENSE", 20_000);
        var feeId = await ReadIdAsync(await superAdmin.SendAsync(
            HttpMethod.Post, $"{room.Path}/service-fees", new { name = "Rác", basis = "PER_ROOM", unitPrice = 20_000 }));
        (string Kind, long Id)[] targets =
        [
            ("FUND_ENTRY", expenseId), ("FUND", accountId), ("SERVICE_FEE", feeId), ("FUND_ENTRY", rentId), ("BILL", bill), ("TENANT", room.TenantId), ("ROOM", room.RoomId),
        ];

        foreach (var (kind, id) in targets)
        {
            var before = await ReadAsync(room);

            var name = (await DeleteAndGetImpactAsync(superAdmin, room.Trash, kind, id)).GetProperty("name").GetString()!;
            await EnsureAsync(await RestoreAsync(superAdmin, room.Trash, name));
            Assert.Equal((kind, before), (kind, await ReadAsync(room)));

            await DeleteAndGetImpactAsync(superAdmin, room.Trash, kind, id);
            await EnsureAsync(await PurgeAsync(superAdmin, room.Trash, name));
            Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(superAdmin, room.Trash, kind, id)).StatusCode);
        }

        // Xoá hẳn là không còn dòng nào trong cơ sở dữ liệu
        Assert.Equal(0, await ScalarAsync($"SELECT count(*)::int AS \"Value\" FROM rental.leases WHERE id = {room.LeaseId}"));
        Assert.Equal(0, await ScalarAsync($"SELECT count(*)::int AS \"Value\" FROM rental.tenants WHERE id = {room.TenantId}"));
    }

    // Xoá khách đang ở: phòng thành trống; đã cho người khác thuê thì chưa khôi phục được
    [Fact]
    public async Task DeletingTheTenantFreesTheRoom()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var room = await LeaseAsync(superAdmin);
        await DeleteAndGetImpactAsync(superAdmin, room.Trash, "TENANT", room.TenantId);
        Assert.Equal("VACANT", (await superAdmin.GetJsonAsync(room.RoomPath)).GetProperty("status").GetString());

        var next = await CreateLeaseAsync(superAdmin, room.Path, room.RoomPath, "Người mới");

        Assert.Equal("RESTORE_DEPENDENCY", await ApiTestClient.ReadErrorCodeAsync(await RestoreAsync(superAdmin, room.Trash, "Khách thử")));
        Assert.NotEqual(room.LeaseId, next);
    }

    // PF26: các trường hợp hoá đơn không xoá, không khôi phục được
    [Fact]
    public async Task BillIsKeptWhenDeletingOrRestoringWouldBreakOtherBills()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var room = await LeaseAsync(superAdmin);
        await BillAsync(room, November, "1370", "91.5");
        var december = await BillAsync(room, December, "1400", "92");
        var receiptId = await PayAsync(room, NovemberTotal + 100_000);
        await AssertBlockedAsync(await PreviewAsync(superAdmin, room.Trash, "BILL", december), "trả chung");
        await DeleteAndGetImpactAsync(superAdmin, room.Trash, "FUND_ENTRY", receiptId);

        var impact = await DeleteAndGetImpactAsync(superAdmin, room.Trash, "BILL", december);
        Assert.Equal(-DecemberTotal, Read(impact.GetProperty("revenue"), "change"));
        var code = impact.GetProperty("name").GetString()!;
        var newDecember = await BillAsync(room, December, "1410", "92");
        await AssertBlockedAsync(await RestoreAsync(superAdmin, room.Trash, code), "hoá đơn khác của tháng");
        await DeleteAndGetImpactAsync(superAdmin, room.Trash, "BILL", newDecember);
        await AssertBlockedAsync(await RestoreAsync(superAdmin, room.Trash, code), "chỉ số đã sửa");
    }

    // Hết 30 ngày thì máy chủ xoá hẳn; khu có mục trong Thùng rác vẫn xoá hẳn được
    [Fact]
    public async Task ExpiredItemsArePurgedAndThePropertyCanStillBeDeleted()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var room = await LeaseAsync(superAdmin);
        await BillAsync(room, November, "1370", "91.5");
        await DeleteAndGetImpactAsync(superAdmin, room.Trash, "ROOM", room.RoomId);
        var (otherId, _, _) = await AddLeasedRoomAsync(superAdmin, room.Path, room.PropertyId, "102", "Khách hai");
        await DeleteAndGetImpactAsync(superAdmin, room.Trash, "ROOM", otherId);
        var entryId = await FindEntryIdAsync(superAdmin, room.Trash, "101");
        await _app.Auth.QueryAsync(dbContext => dbContext.Database.ExecuteSqlAsync(
            $"UPDATE rental.trash_entries SET deleted_at = deleted_at - interval '30 days' WHERE id = {entryId}", TestContext.Current.CancellationToken));

        await _app.PurgeExpiredItemsAsync();

        Assert.Equal(0, await ScalarAsync($"SELECT count(*)::int AS \"Value\" FROM rental.rooms WHERE id = {room.RoomId}"));
        Assert.Equal(1, await ScalarAsync($"SELECT count(*)::int AS \"Value\" FROM rental.rooms WHERE id = {otherId}"));
        var code = (await superAdmin.GetJsonAsync(room.Path)).GetProperty("code").GetString()!;
        var impact = await superAdmin.GetJsonAsync($"/api/rental/admin/properties/{room.PropertyId}/deletion-impact");
        Assert.Equal(code, impact.GetProperty("name").GetString());
        await DeletePropertyPermanentlyAsync(superAdmin, room.PropertyId, code);
    }

    // Phiếu chuyển quỹ đã xoá nằm ở cả hai khu: xoá hẳn một khu thì phiếu ở khu kia mất theo, không chặn việc dọn Thùng rác
    [Fact]
    public async Task PropertyIsPurgedEvenWhenADeletedTransferReachedAnotherProperty()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var from = await LeaseAsync(superAdmin);
        var to = await LeaseAsync(superAdmin);
        var before = await CashAsync(to);
        var transferId = await ReadIdAsync(await superAdmin.SendAsync(HttpMethod.Post, $"{from.Path}/fund-entries", new
        {
            idempotencyKey = Guid.NewGuid().ToString(), kind = "FUND_TRANSFER", amount = 100_000, fundId = from.CashFundId, toFundId = to.CashFundId, description = "Thử",
        }));
        await DeleteAndGetImpactAsync(superAdmin, from.Trash, "FUND_ENTRY", transferId);
        var code = (await superAdmin.GetJsonAsync(from.Path)).GetProperty("code").GetString()!;

        await DeletePropertyPermanentlyAsync(superAdmin, from.PropertyId, code);

        Assert.Equal(before, await CashAsync(to));
        Assert.Equal(0, await ScalarAsync(
            $"SELECT count(*)::int AS \"Value\" FROM rental.fund_entries WHERE fund_id = {to.CashFundId} AND kind = 'FUND_TRANSFER'"));
    }

    // Xoá phiếu cũ của tài khoản đã xoá làm tài khoản lệch khác 0: vẫn phải thấy số đó, không thì tổng quỹ sai mà không biết vì sao
    [Fact]
    public async Task DeletedAccountWithMoneyStaysVisibleInTheCashbook()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var room = await LeaseAsync(superAdmin);
        var accountId = await ReadIdAsync(await superAdmin.SendAsync(
            HttpMethod.Post, $"{room.Path}/funds", new { name = "VCB", bankName = "Vietcombank", accountNumber = "0123", openingBalance = 0 }));
        var account = room with { CashFundId = accountId };
        var incomeId = await CreateEntryAsync(account, "OTHER_IN", 50_000);
        await CreateEntryAsync(account, "EXPENSE", 50_000);
        await DeleteAndGetImpactAsync(superAdmin, room.Trash, "FUND", accountId);
        Assert.Equal(1, (await superAdmin.GetJsonAsync($"{room.Path}/funds")).GetArrayLength());

        await DeleteAndGetImpactAsync(superAdmin, room.Trash, "FUND_ENTRY", incomeId);

        var shown = (await superAdmin.GetJsonAsync($"{room.Path}/funds")).EnumerateArray().Single(fund => Read(fund, "id") == accountId);
        Assert.Equal((-50_000, false, true), (Read(shown, "balance"), shown.GetProperty("isActive").GetBoolean(), shown.GetProperty("isDeleted").GetBoolean()));
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static async Task<LeasedRoom> LeaseAsync(ApiTestClient client)
    {
        var propertyId = await CreatePropertyAsync(client);
        var path = $"/api/rental/properties/{propertyId}";
        var (roomId, leaseId, tenantId) = await AddLeasedRoomAsync(client, path, propertyId, "101", "Khách thử");
        var cashFundId = (await client.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        return new LeasedRoom(client, propertyId, path, roomId, leaseId, tenantId, cashFundId);
    }

    private static async Task<(long RoomId, long LeaseId, long TenantId)> AddLeasedRoomAsync(
        ApiTestClient client, string path, long propertyId, string code, string tenantName)
    {
        var roomId = await ReadIdAsync(await CreateRoomAsync(client, propertyId, code));
        var leaseId = await CreateLeaseAsync(client, path, $"{path}/rooms/{roomId}", tenantName);
        var tenant = (await client.GetJsonAsync($"{path}/tenants")).EnumerateArray().Single(row => row.GetProperty("fullName").GetString() == tenantName);
        return (roomId, leaseId, Read(tenant, "id"));
    }

    private static async Task<long> CreateLeaseAsync(ApiTestClient client, string path, string roomPath, string tenantName) => await ReadIdAsync(
        await client.SendAsync(HttpMethod.Post, $"{roomPath}/leases", new
        {
            idempotencyKey = Guid.NewGuid().ToString(), mainTenantName = tenantName, startDate = "2026-11-01", rent = 2_000_000,
            depositAmount = 1_000_000, occupantCount = 1, vehicleCount = 0, electricityReading = "1250", waterReading = "85",
            depositFundId = (await client.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64(),
        }));

    private static async Task<long> BillAsync(LeasedRoom room, string period, string electricity, string water)
    {
        var response = await room.Client.SendAsync(HttpMethod.Post, $"{room.Path}/bills", new
        {
            period,
            readings = new[] { new { leaseId = room.LeaseId, electricity = new { reading = electricity }, water = new { reading = water } } },
        });
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement[0].GetProperty("id").GetInt64();
    }

    private static async Task<long> PayAsync(LeasedRoom room, long amount) => await ReadIdAsync(await room.Client.SendAsync(
        HttpMethod.Post, $"{room.Path}/leases/{room.LeaseId}/rent-receipts", new { idempotencyKey = Guid.NewGuid().ToString(), amount, fundId = room.CashFundId }));

    private static async Task<long> CreateEntryAsync(LeasedRoom room, string kind, long amount) => await ReadIdAsync(await room.Client.SendAsync(
        HttpMethod.Post, $"{room.Path}/fund-entries", new { idempotencyKey = Guid.NewGuid().ToString(), kind, amount, fundId = room.CashFundId, description = "Thử" }));

    // Mọi màn của khu đọc ra, để so trước và sau
    private static async Task<string> ReadAsync(LeasedRoom room)
    {
        string[] paths = ["/rooms", "/tenants", "/funds", "/service-fees", "/fund-entries", $"/bills?period={November}", $"/report?period={November}", $"/rooms/{room.RoomId}"];
        var screens = new List<string>();
        foreach (var path in paths)
        {
            var response = await room.Client.GetAsync(room.Path + path);
            screens.Add(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        return string.Join('\n', screens);
    }

    private static async Task<(int Rooms, int Tenants, int Bills, int Entries)> CountsAsync(LeasedRoom room) => (
        (await room.Client.GetJsonAsync($"{room.Path}/rooms")).GetArrayLength(),
        (await room.Client.GetJsonAsync($"{room.Path}/tenants")).GetArrayLength(),
        (await room.Client.GetJsonAsync($"{room.Path}/bills?period={November}")).GetArrayLength(),
        (await room.Client.GetJsonAsync($"{room.Path}/fund-entries")).GetProperty("items").GetArrayLength());

    private static async Task<long> CashAsync(LeasedRoom room) => Read((await room.Client.GetJsonAsync($"{room.Path}/funds"))[0], "balance");

    private Task<int> ScalarAsync(FormattableString query) =>
        _app.Auth.QueryAsync(dbContext => dbContext.Database.SqlQuery<int>(query).SingleAsync(TestContext.Current.CancellationToken));

    private static async Task EnsureAsync(HttpResponseMessage response) =>
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

    private static async Task AssertBlockedAsync(HttpResponseMessage response, string reasonPart)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Contains(reasonPart, problem.RootElement.GetProperty("reason").GetString(), StringComparison.Ordinal);
    }

    private static long Read(JsonElement element, string property) => element.GetProperty(property).GetInt64();

    private sealed record LeasedRoom(
        ApiTestClient Client, long PropertyId, string Path, long RoomId, long LeaseId, long TenantId, long CashFundId)
    {
        public string RoomPath => $"{Path}/rooms/{RoomId}";

        public string Trash => RentalTrash(PropertyId);
    }
}
