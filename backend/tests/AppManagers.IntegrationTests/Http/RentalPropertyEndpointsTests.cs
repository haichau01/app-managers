using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Cashbook;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Khu, phòng, phí dịch vụ, tài khoản quản lý khu, nhật ký riêng (PF01, PF02, PF13, PF14, PF21).</summary>
public sealed class RentalPropertyEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly RentalTestApp _app = new(database);

    [Fact]
    public async Task NewPropertyHasOneCashFund()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);

        var funds = await _app.Auth.QueryAsync(dbContext =>
            dbContext.Set<Fund>().Where(fund => fund.PropertyId == propertyId).ToListAsync(TestContext.Current.CancellationToken));

        var fund = Assert.Single(funds);
        Assert.Equal((FundKind.Cash, 0L), (fund.Kind, fund.OpeningBalance));
    }

    [Fact]
    public async Task PropertyCodeIsUnique()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var code = NewPropertyCode();
        (await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody(code))).EnsureSuccessStatusCode();

        // Có dấu cách thừa vẫn là mã đó
        var response = await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody($" {code} "));

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "PROPERTY_CODE_TAKEN");
    }

    // PF25: khu mất hẳn cùng quỹ, phí dịch vụ và dùng lại được mã; nhật ký vẫn còn
    [Fact]
    public async Task EmptyPropertyIsDeletedCompletely()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var code = NewPropertyCode();
        var propertyId = await ReadIdAsync(await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody(code)));
        (await superAdmin.SendAsync(
            HttpMethod.Post, $"/api/rental/properties/{propertyId}/service-fees", new { name = "Rác", basis = "PER_ROOM", unitPrice = 20_000 }))
            .EnsureSuccessStatusCode();
        var path = $"/api/rental/admin/trash/{propertyId}";
        await AssertErrorAsync(await superAdmin.SendAsync(HttpMethod.Delete, $"{path}?confirmedCode={code}"), HttpStatusCode.NotFound, "PROPERTY_NOT_FOUND");
        await AssertErrorAsync(await MoveToTrashAsync(superAdmin, propertyId, "SAI"), HttpStatusCode.BadRequest, "PROPERTY_CODE_MISMATCH");
        (await MoveToTrashAsync(superAdmin, propertyId, code)).EnsureSuccessStatusCode();
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody(code)), HttpStatusCode.Conflict, "PROPERTY_CODE_TAKEN");
        await AssertErrorAsync(await superAdmin.SendAsync(HttpMethod.Delete, path), HttpStatusCode.BadRequest, "PROPERTY_CODE_MISMATCH");
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Delete, $"{path}?confirmedCode=SAI"), HttpStatusCode.BadRequest, "PROPERTY_CODE_MISMATCH");

        (await superAdmin.SendAsync(HttpMethod.Delete, $"{path}?confirmedCode={code}")).EnsureSuccessStatusCode();

        Assert.False(await _app.Auth.QueryAsync(dbContext =>
            dbContext.Set<Fund>().AnyAsync(fund => fund.PropertyId == propertyId, TestContext.Current.CancellationToken)));
        (await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody(code))).EnsureSuccessStatusCode();
        var logs = (await superAdmin.GetJsonAsync($"/api/rental/admin/audit-logs?propertyId={propertyId}")).GetProperty("items").EnumerateArray();
        Assert.Equal(
            ["DELETE_PROPERTY", "TRASH_PROPERTY", "CREATE_SERVICE_FEE", "CREATE_PROPERTY"], logs.Select(log => log.GetProperty("action").GetString()));
    }

    // PF25: hết 30 ngày thì app tự xoá hẳn, nhật ký ghi tên người đã bấm xoá; chưa đủ ngày thì còn khôi phục được
    [Fact]
    public async Task TrashIsDeletedPermanentlyAfterThirtyDays()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var (expired, expiredCode) = await CreateWithCodeAsync();
        var (recent, recentCode) = await CreateWithCodeAsync();
        (await MoveToTrashAsync(superAdmin, expired, expiredCode)).EnsureSuccessStatusCode();
        (await MoveToTrashAsync(superAdmin, recent, recentCode)).EnsureSuccessStatusCode();
        await _app.Auth.QueryAsync(dbContext => dbContext.Database.ExecuteSqlAsync(
            $"""
            UPDATE rental.properties SET deleted_at = deleted_at - CASE id WHEN {expired} THEN interval '30 days' ELSE interval '29 days' END
            WHERE id IN ({expired}, {recent})
            """,
            TestContext.Current.CancellationToken));

        await _app.DeleteExpiredTrashAsync();

        var trash = (await superAdmin.GetJsonAsync("/api/rental/admin/trash")).GetProperty("properties").EnumerateArray()
            .Select(property => property.GetProperty("id").GetInt64()).ToList();
        Assert.DoesNotContain(expired, trash);
        Assert.Contains(recent, trash);
        var log = (await superAdmin.GetJsonAsync($"/api/rental/admin/audit-logs?propertyId={expired}")).GetProperty("items")[0];
        Assert.Equal("DELETE_PROPERTY", log.GetProperty("action").GetString());
        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/trash/{recent}/restore")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await superAdmin.GetAsync($"/api/rental/properties/{recent}")).StatusCode);

        async Task<(long Id, string Code)> CreateWithCodeAsync()
        {
            var code = NewPropertyCode();
            return (await ReadIdAsync(await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody(code))), code);
        }
    }

    // PF25: quản lý của khu đã xoá không vào được khu nào, nhưng còn trong danh sách để giao khu khác
    [Fact]
    public async Task ManagerOfADeletedPropertyCanBeGivenAnotherOne()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var deletedCode = NewPropertyCode();
        var deletedId = await ReadIdAsync(
            await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", PropertyBody(deletedCode)));
        var otherId = await CreatePropertyAsync(superAdmin);
        var (manager, userId) = await _app.SignInNewManagerAsync(superAdmin, deletedId);
        using var managerScope = manager;

        (await MoveToTrashAsync(superAdmin, deletedId, deletedCode)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync($"/api/rental/properties/{deletedId}")).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await FindManagerAsync()).GetProperty("propertyId").ValueKind);

        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/trash/{deletedId}/restore")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync($"/api/rental/properties/{deletedId}")).StatusCode);

        await DeletePropertyPermanentlyAsync(superAdmin, deletedId, deletedCode);
        Assert.Equal(JsonValueKind.Null, (await FindManagerAsync()).GetProperty("propertyId").ValueKind);

        (await superAdmin.SendAsync(
            HttpMethod.Put, $"/api/rental/admin/managers/{userId}", new { propertyId = otherId, lastName = "Trần", firstName = "Khu" }))
            .EnsureSuccessStatusCode();

        Assert.Equal(otherId, (await FindManagerAsync()).GetProperty("propertyId").GetInt64());
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync($"/api/rental/properties/{otherId}")).StatusCode);

        async Task<JsonElement> FindManagerAsync() =>
            (await superAdmin.GetJsonAsync("/api/rental/admin/managers")).EnumerateArray()
                .Single(row => row.GetProperty("userId").GetInt64() == userId);
    }

    [Fact]
    public async Task ManagerChangesSettingsButNotCode()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        using var managerScope = manager;
        var before = await manager.GetJsonAsync($"/api/rental/properties/{propertyId}");

        var body = new { code = "ZZ", name = "Khu mới", electricityPrice = 4_000, waterPricing = "PER_PERSON", waterPrice = 80_000, billingDay = 25 };
        (await manager.SendAsync(HttpMethod.Put, $"/api/rental/properties/{propertyId}", body)).EnsureSuccessStatusCode();

        var after = await manager.GetJsonAsync($"/api/rental/properties/{propertyId}");
        Assert.Equal(before.GetProperty("code").GetString(), after.GetProperty("code").GetString());
        Assert.Equal("Khu mới", after.GetProperty("name").GetString());
        Assert.Equal(4_000, after.GetProperty("electricityPrice").GetInt64());
        Assert.Equal("PER_PERSON", after.GetProperty("waterPricing").GetString());
        Assert.Equal(25, after.GetProperty("billingDay").GetInt32());
    }

    [Fact]
    public async Task RoomCodeIsUniqueInsideOneProperty()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var otherPropertyId = await CreatePropertyAsync(superAdmin);
        (await CreateRoomAsync(superAdmin, propertyId, "A1")).EnsureSuccessStatusCode();

        await AssertErrorAsync(await CreateRoomAsync(superAdmin, propertyId, "a1"), HttpStatusCode.Conflict, "ROOM_CODE_TAKEN");
        Assert.Equal(HttpStatusCode.Created, (await CreateRoomAsync(superAdmin, otherPropertyId, "A1")).StatusCode);
    }

    [Fact]
    public async Task RoomsAreListedByShortCodeFirstAndCanBeChanged()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        (await CreateRoomAsync(superAdmin, propertyId, "1001")).EnsureSuccessStatusCode();
        var roomId = await ReadIdAsync(await CreateRoomAsync(superAdmin, propertyId, "101"));

        var changed = new { code = "101", floorOrWing = " Tầng 1 ", rent = 2_500_000, maxOccupants = 2, isUnderRepair = true };
        (await superAdmin.SendAsync(HttpMethod.Put, $"/api/rental/properties/{propertyId}/rooms/{roomId}", changed)).EnsureSuccessStatusCode();

        var rooms = (await superAdmin.GetJsonAsync($"/api/rental/properties/{propertyId}/rooms")).EnumerateArray().ToList();
        Assert.Equal(["101", "1001"], rooms.Select(room => room.GetProperty("code").GetString()));
        Assert.Equal("UNDER_REPAIR", rooms[0].GetProperty("status").GetString());
        Assert.Equal("Tầng 1", rooms[0].GetProperty("floorOrWing").GetString());
        Assert.Equal(JsonValueKind.Null, rooms[1].GetProperty("floorOrWing").ValueKind);
        Assert.Equal(2_500_000, rooms[0].GetProperty("rent").GetInt64());
        Assert.Equal("VACANT", rooms[1].GetProperty("status").GetString());
    }

    // Id phòng của khu khác ghép vào đường dẫn khu mình cũng không mở được
    [Fact]
    public async Task RoomOfAnotherPropertyIsNotFound()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var otherPropertyId = await CreatePropertyAsync(superAdmin);
        var otherRoomId = await ReadIdAsync(await CreateRoomAsync(superAdmin, otherPropertyId, "101"));
        var path = $"/api/rental/properties/{propertyId}/rooms/{otherRoomId}";
        var change = new { code = "999", rent = 1, maxOccupants = 1 };

        await AssertErrorAsync(await superAdmin.GetAsync(path), HttpStatusCode.NotFound, "ROOM_NOT_FOUND");
        await AssertErrorAsync(await superAdmin.SendAsync(HttpMethod.Put, path, change), HttpStatusCode.NotFound, "ROOM_NOT_FOUND");
    }

    [Fact]
    public async Task ServiceFeeCanBeAddedAndRetired()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var path = $"/api/rental/properties/{propertyId}/service-fees";
        var feeId = await ReadIdAsync(await superAdmin.SendAsync(HttpMethod.Post, path, new { name = "Wifi", basis = "PER_ROOM", unitPrice = 100_000 }));

        var retired = new { name = "Wifi", basis = "PER_PERSON", unitPrice = 50_000, isActive = false };
        (await superAdmin.SendAsync(HttpMethod.Put, $"{path}/{feeId}", retired)).EnsureSuccessStatusCode();

        var fee = Assert.Single((await superAdmin.GetJsonAsync(path)).EnumerateArray());
        Assert.Equal("PER_PERSON", fee.GetProperty("basis").GetString());
        Assert.Equal(50_000, fee.GetProperty("unitPrice").GetInt64());
        Assert.False(fee.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task OnlyOwnersCanBeAssigned()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var username = await _app.Auth.CreateUserAsync();
        var ownerId = await _app.Auth.FindUserIdAsync(username);
        Assert.Contains(ownerId, await AssignableOwnerIdsAsync(superAdmin));

        (await AssignOwnerAsync(superAdmin, ownerId, propertyId)).EnsureSuccessStatusCode();
        Assert.DoesNotContain(ownerId, await AssignableOwnerIdsAsync(superAdmin));

        await _app.Auth.MakeCashierAsync(username);
        await AssertErrorAsync(await AssignOwnerAsync(superAdmin, ownerId, propertyId), HttpStatusCode.Conflict, "ACCOUNT_NOT_ASSIGNABLE");
    }

    // Tài khoản chủ tiệm chỉ khoá, đặt lại mật khẩu được ở M20
    [Fact]
    public async Task OwnerAccountIsNotManagedHere()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var ownerId = await _app.Auth.FindUserIdAsync(await _app.Auth.CreateUserAsync());
        (await AssignOwnerAsync(superAdmin, ownerId, propertyId)).EnsureSuccessStatusCode();

        var response = await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/managers/{ownerId}/lock");

        await AssertErrorAsync(response, HttpStatusCode.NotFound, "USER_NOT_FOUND");
    }

    [Fact]
    public async Task DuplicateUsernameCreatesNothing()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var username = await _app.Auth.CreateUserAsync();

        var response = await superAdmin.SendAsync(
            HttpMethod.Post, "/api/rental/admin/managers", new { propertyId, username, firstName = "Khu", password = AuthTestServices.Password });

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "USERNAME_TAKEN");
        Assert.Empty(await ManagersOfAsync(superAdmin, propertyId));
    }

    [Fact]
    public async Task ManagerCanBeRenamedLockedAndUnlocked()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var (manager, userId) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        using var managerScope = manager;

        // Chỉ đổi tên, vẫn khu đó: không bắt đăng nhập lại
        (await superAdmin.SendAsync(
            HttpMethod.Put, $"/api/rental/admin/managers/{userId}", new { propertyId, lastName = "Lê", firstName = "Tư" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync("/api/rental/access")).StatusCode);

        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/managers/{userId}/lock")).EnsureSuccessStatusCode();
        var locked = Assert.Single(await ManagersOfAsync(superAdmin, propertyId));
        Assert.Equal(("Lê Tư", "LOCKED"), (locked.GetProperty("fullName").GetString(), locked.GetProperty("status").GetString()));

        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/rental/admin/managers/{userId}/unlock")).EnsureSuccessStatusCode();
        var unlocked = Assert.Single(await ManagersOfAsync(superAdmin, propertyId));
        Assert.Equal("ACTIVE", unlocked.GetProperty("status").GetString());
    }

    [Fact]
    public async Task PropertyListShowsRoomsAndManagers()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        manager.Dispose();
        (await CreateRoomAsync(superAdmin, propertyId, "101")).EnsureSuccessStatusCode();

        var property = (await superAdmin.GetJsonAsync("/api/rental/admin/properties")).EnumerateArray()
            .Single(item => item.GetProperty("id").GetInt64() == propertyId);

        Assert.Equal((1, 0), (property.GetProperty("roomCount").GetInt32(), property.GetProperty("occupiedRoomCount").GetInt32()));
        Assert.Equal("Trần Khu", Assert.Single(property.GetProperty("managerNames").EnumerateArray()).GetString());
    }

    // PF21: nhật ký phòng trọ tách khỏi rửa xe, mỗi khu chỉ thấy phần của mình
    [Fact]
    public async Task AuditLogStaysInsideItsProperty()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin, "Khu Alpha");
        var otherPropertyId = await CreatePropertyAsync(superAdmin, "Khu Beta");
        var (manager, userId) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        manager.Dispose();
        (await superAdmin.SendAsync(
            HttpMethod.Put,
            $"/api/rental/admin/managers/{userId}",
            new { propertyId = otherPropertyId, lastName = "Trần", firstName = "Khu" })).EnsureSuccessStatusCode();
        (await CreateRoomAsync(superAdmin, propertyId, "101")).EnsureSuccessStatusCode();

        var log = await superAdmin.GetJsonAsync($"/api/rental/properties/{propertyId}/audit-logs");
        var otherLog = await superAdmin.GetJsonAsync($"/api/rental/properties/{otherPropertyId}/audit-logs");
        var carWashLog = (await superAdmin.GetJsonAsync("/api/audit-logs")).GetRawText();
        var wholeLog = (await superAdmin.GetJsonAsync("/api/rental/admin/audit-logs")).GetProperty("items").EnumerateArray().ToList();

        Assert.Equal(["CREATE_ROOM", "UNASSIGN_PROPERTY", "CREATE_USER", "CREATE_PROPERTY"], Actions(log));
        Assert.Equal(["ASSIGN_PROPERTY", "CREATE_PROPERTY"], Actions(otherLog));
        Assert.DoesNotContain("Khu Beta", log.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("Khu Alpha", otherLog.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("CREATE_PROPERTY", carWashLog, StringComparison.Ordinal);
        Assert.DoesNotContain(AuthTestServices.Password, log.GetRawText(), StringComparison.Ordinal);
        Assert.Contains(wholeLog, entry => entry.GetProperty("propertyName").GetString() == "Khu Beta");

        // Tìm theo tên người, theo giá trị đã ghi và theo việc; vẫn chỉ trong khu đang xem
        var path = $"/api/rental/properties/{propertyId}/audit-logs";
        Assert.Equal(["CREATE_PROPERTY"], Actions(await superAdmin.GetJsonAsync($"{path}?search=khu%20alpha")));
        Assert.Equal(["CREATE_ROOM"], Actions(await superAdmin.GetJsonAsync($"{path}?search=them%20phong&action=CREATE_ROOM")));
        Assert.Empty(Actions(await superAdmin.GetJsonAsync($"{path}?search=khu%20beta")));
        Assert.Contains("CREATE_PROPERTY", Actions(await superAdmin.GetJsonAsync("/api/rental/admin/audit-logs?search=khu%20beta")));

        // Trạng thái ghi thành chữ, không phải số của enum
        var createdRoom = log.GetProperty("items")[0].GetProperty("newValues");
        Assert.Equal("VACANT", createdRoom.GetProperty("status").GetString());
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static async Task<List<long>> AssignableOwnerIdsAsync(ApiTestClient superAdmin) =>
        [.. (await superAdmin.GetJsonAsync("/api/rental/admin/assignable-owners")).EnumerateArray().Select(owner => owner.GetProperty("userId").GetInt64())];

    private static async Task<List<JsonElement>> ManagersOfAsync(ApiTestClient superAdmin, long propertyId) =>
    [
        .. (await superAdmin.GetJsonAsync("/api/rental/admin/managers")).EnumerateArray()
            .Where(manager => manager.GetProperty("propertyId").GetInt64() == propertyId),
    ];

    private static List<string?> Actions(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(entry => entry.GetProperty("action").GetString())];

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, await ApiTestClient.ReadErrorCodeAsync(response));
    }
}
