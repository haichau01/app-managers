using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using static AppManagers.IntegrationTests.Http.RentalTestApp;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Khách thuê, ảnh CCCD, hợp đồng, nhận cọc (PF08–PF10, PNT08) với PostgreSQL thật.</summary>
public sealed class RentalLeasingEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string IdNumber = "079096001234";

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

    private readonly RentalTestApp _app = new(database);

    // Kế hoạch R4: cho thuê một phòng trống từ đầu đến cuối; gửi lại chỉ ghi một hợp đồng, một phiếu cọc
    [Fact]
    public async Task LeasingAVacantRoomRecordsEverythingOnce()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var propertyId = await CreatePropertyAsync(superAdmin);
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        using var managerScope = manager;
        var setup = await SetupAsync(manager, propertyId);
        var feeId = await ReadIdAsync(await manager.SendAsync(
            HttpMethod.Post, $"{setup.Path}/service-fees", new { name = "Wifi", basis = "PER_ROOM", unitPrice = 50_000 }));
        var body = setup.Lease with { ServiceFeeIds = [feeId] };

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CreateLeaseAsync(manager, setup, body)));

        var leaseIds = new HashSet<long>();
        foreach (var response in responses)
        {
            leaseIds.Add(await ReadIdAsync(response));
        }

        Assert.Single(leaseIds);
        var room = await manager.GetJsonAsync(setup.RoomPath);
        var lease = room.GetProperty("currentLease");
        Assert.Equal("OCCUPIED", room.GetProperty("status").GetString());
        Assert.Equal("Võ Minh Khôi", lease.GetProperty("mainTenant").GetProperty("fullName").GetString());
        Assert.Equal(2_500_000, lease.GetProperty("depositHeld").GetInt64());
        Assert.Equal("Wifi", Assert.Single(lease.GetProperty("serviceFees").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal("2000", lease.GetProperty("latestReading").GetProperty("electricityReading").GetString());
        Assert.Equal("50", lease.GetProperty("latestReading").GetProperty("waterReading").GetString());

        var entry = Assert.Single((await manager.GetJsonAsync($"{setup.Path}/fund-entries")).GetProperty("items").EnumerateArray());
        Assert.Equal("DEPOSIT_IN", entry.GetProperty("kind").GetString());
        Assert.EndsWith("-PT00001", entry.GetProperty("code").GetString(), StringComparison.Ordinal);
        Assert.Equal(2_500_000, await CashBalanceAsync(manager, setup));

        var listed = Assert.Single((await manager.GetJsonAsync($"{setup.Path}/rooms")).EnumerateArray());
        Assert.Equal("Võ Minh Khôi", listed.GetProperty("lease").GetProperty("mainTenantName").GetString());
        var tenant = Assert.Single((await manager.GetJsonAsync($"{setup.Path}/tenants")).EnumerateArray());
        Assert.Equal("104", tenant.GetProperty("currentRoomCode").GetString());

        LeaseBody[] changedBodies =
        [
            body with { Rent = 1 },
            body with { ElectricityReading = "2100" },
            body with { WaterReading = "51" },
            body with { ServiceFeeIds = [] },
            body with { DepositFundId = body.DepositFundId + 1 },
            body with { DepositReceived = 1_000_000 },
        ];
        foreach (var changed in changedBodies)
        {
            await AssertErrorAsync(await CreateLeaseAsync(manager, setup, changed), HttpStatusCode.Conflict, IdempotencyCheck.KeyReusedCode);
        }

        await AssertErrorAsync(
            await CreateLeaseAsync(manager, setup, body with { IdempotencyKey = NewKey() }), HttpStatusCode.Conflict, "ROOM_NOT_VACANT");
    }

    // Mất mạng lúc lưu thì app gửi lại cùng mã: chỉ có một khách, kể cả khi là người ở cùng
    [Fact]
    public async Task SendingTheSameNewTenantAgainAddsOnlyOneTenant()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var setup = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));
        var leaseId = await ReadIdAsync(await CreateLeaseAsync(superAdmin, setup, setup.Lease));
        var key = NewKey();
        var body = new { idempotencyKey = key, fullName = "Trần Văn Hùng", phone = "0912 345 678", coOccupantOfLeaseId = leaseId };

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/tenants", body)));

        var tenantIds = new HashSet<long>();
        foreach (var response in responses)
        {
            tenantIds.Add(await ReadIdAsync(response));
        }

        Assert.Single(tenantIds);
        Assert.Equal(2, (await superAdmin.GetJsonAsync($"{setup.Path}/tenants")).GetArrayLength());
        var coOccupants = (await superAdmin.GetJsonAsync(setup.RoomPath)).GetProperty("currentLease").GetProperty("coOccupants");
        Assert.Equal(tenantIds.Single(), Assert.Single(coOccupants.EnumerateArray()).GetProperty("id").GetInt64());

        // Cùng số điện thoại, chỉ khác cách gõ, là cùng nội dung
        Assert.Equal(
            tenantIds.Single(),
            await ReadIdAsync(await superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/tenants", body with { phone = "0912345678" })));
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/tenants", body with { fullName = "Trần Văn Hưng" }),
            HttpStatusCode.Conflict,
            IdempotencyCheck.KeyReusedCode);
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/tenants", new { fullName = "Khách không mã" }),
            HttpStatusCode.BadRequest,
            IdempotencyCheck.InvalidKeyCode);
    }

    // 17.5 quy tắc 16: nhận trước một phần, ghi lùi ngày được; phần thiếu nhận sau
    [Fact]
    public async Task PartOfTheDepositCanBeReceivedOnAnEarlierDay()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var setup = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));
        // App gửi giờ tròn phút, kèm độ lệch +07:00
        var now = DateTimeOffset.FromUnixTimeSeconds(TimeProvider.System.GetUtcNow().ToUnixTimeSeconds()).ToOffset(TimeSpan.FromHours(7));
        var startDate = VietnamClock.DateOf(now).AddDays(-10);
        (await superAdmin.SendAsync(
            HttpMethod.Put, $"{setup.Path}/funds/{setup.Lease.DepositFundId}", new { name = "Tiền mặt", openingBalance = 0, startDate })).EnsureSuccessStatusCode();
        var body = setup.Lease with { DepositReceived = 1_000_000, DepositOccurredAt = now - TimeSpan.FromDays(2) };

        await AssertErrorAsync(
            await CreateLeaseAsync(superAdmin, setup, body with { DepositReceived = 2_500_001 }), HttpStatusCode.Conflict, "DEPOSIT_EXCEEDED");
        await AssertErrorAsync(
            await CreateLeaseAsync(superAdmin, setup, body with { DepositReceived = -1 }), HttpStatusCode.BadRequest, "INVALID_FUND_ENTRY_AMOUNT");
        foreach (var wrongTime in new[] { now + TimeSpan.FromDays(1), now - TimeSpan.FromDays(12) })
        {
            await AssertErrorAsync(
                await CreateLeaseAsync(superAdmin, setup, body with { DepositOccurredAt = wrongTime }), HttpStatusCode.BadRequest, "INVALID_FUND_ENTRY_TIME");
        }

        var leaseId = await ReadIdAsync(await CreateLeaseAsync(superAdmin, setup, body));
        Assert.Equal(leaseId, await ReadIdAsync(await CreateLeaseAsync(superAdmin, setup, body)));
        await AssertErrorAsync(
            await CreateLeaseAsync(superAdmin, setup, body with { DepositOccurredAt = now - TimeSpan.FromDays(3) }), HttpStatusCode.Conflict, IdempotencyCheck.KeyReusedCode);
        Assert.Equal(1_000_000, await DepositHeldAsync(superAdmin, setup));

        var rest = new { idempotencyKey = NewKey(), amount = 1_500_000, fundId = setup.Lease.DepositFundId, occurredAt = now - TimeSpan.FromDays(1) };
        (await superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/leases/{leaseId}/deposits", rest)).EnsureSuccessStatusCode();
        Assert.Equal(2_500_000, await DepositHeldAsync(superAdmin, setup));
        var days = (await superAdmin.GetJsonAsync($"{setup.Path}/fund-entries")).GetProperty("items").EnumerateArray()
            .Select(entry => VietnamClock.DateOf(entry.GetProperty("occurredAt").GetDateTimeOffset()));
        Assert.Equal([VietnamClock.DateOf(now - TimeSpan.FromDays(1)), VietnamClock.DateOf(now - TimeSpan.FromDays(2))], days);
    }

    [Fact]
    public async Task LeaseCanStartBeforeAnyDepositIsReceived()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var setup = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));
        var body = setup.Lease with { DepositReceived = 0, DepositFundId = null };

        await ReadIdAsync(await CreateLeaseAsync(superAdmin, setup, body));
        await ReadIdAsync(await CreateLeaseAsync(superAdmin, setup, body));

        Assert.Equal(0, await DepositHeldAsync(superAdmin, setup));
        Assert.Equal(0, await CashBalanceAsync(superAdmin, setup));
    }

    [Fact]
    public async Task FailedLeaseLeavesTheRoomVacant()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var setup = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));
        var other = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));

        // Quỹ, khách, phí của khu khác đều như không có
        await AssertErrorAsync(
            await CreateLeaseAsync(superAdmin, setup, setup.Lease with { DepositFundId = other.Lease.DepositFundId }), HttpStatusCode.NotFound, "FUND_NOT_FOUND");
        await AssertErrorAsync(
            await CreateLeaseAsync(superAdmin, setup, setup.Lease with { MainTenantId = other.Lease.MainTenantId }), HttpStatusCode.NotFound, "TENANT_NOT_FOUND");
        await AssertErrorAsync(
            await CreateLeaseAsync(superAdmin, setup, setup.Lease with { ServiceFeeIds = [999_999] }), HttpStatusCode.NotFound, "SERVICE_FEE_NOT_FOUND");
        await AssertErrorAsync(
            await CreateLeaseAsync(superAdmin, setup, setup.Lease with { WaterReading = null }), HttpStatusCode.BadRequest, "INVALID_METER_READING");

        var room = await superAdmin.GetJsonAsync(setup.RoomPath);
        Assert.Equal("VACANT", room.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, room.GetProperty("currentLease").ValueKind);
        Assert.Equal(0, await CashBalanceAsync(superAdmin, setup));
    }

    // Cọc không có doanh thu hay phiếu tay: chỉ nhận qua hợp đồng, huỷ phiếu thì nhận lại được, không quá số thoả thuận
    [Fact]
    public async Task CancelledDepositCanBeReceivedAgain()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var setup = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));
        var leaseId = await ReadIdAsync(await CreateLeaseAsync(superAdmin, setup, setup.Lease));
        var fundId = setup.Lease.DepositFundId;
        var entryId = (await superAdmin.GetJsonAsync($"{setup.Path}/fund-entries")).GetProperty("items")[0].GetProperty("id").GetInt64();

        await AssertErrorAsync(await ReceiveAsync(NewKey(), 1), HttpStatusCode.Conflict, "DEPOSIT_EXCEEDED");
        (await superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/fund-entries/{entryId}/cancel", new { reason = "Ghi nhầm quỹ" })).EnsureSuccessStatusCode();
        Assert.Equal(0, await DepositHeldAsync(superAdmin, setup));

        var key = NewKey();
        (await ReceiveAsync(key, 1_000_000)).EnsureSuccessStatusCode();
        (await ReceiveAsync(key, 1_000_000)).EnsureSuccessStatusCode();
        Assert.Equal(1_000_000, await DepositHeldAsync(superAdmin, setup));
        Assert.Equal(1_000_000, await CashBalanceAsync(superAdmin, setup));
        await AssertErrorAsync(await ReceiveAsync(key, 2), HttpStatusCode.Conflict, IdempotencyCheck.KeyReusedCode);
        await AssertErrorAsync(await ReceiveAsync(NewKey(), 0), HttpStatusCode.BadRequest, "INVALID_FUND_ENTRY_AMOUNT");

        var manualEntry = new { idempotencyKey = NewKey(), kind = "DEPOSIT_IN", amount = 1, fundId, description = "Cọc ghi tay" };
        await AssertErrorAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/fund-entries", manualEntry), HttpStatusCode.BadRequest, "INVALID_CHOICE");

        Task<HttpResponseMessage> ReceiveAsync(string idempotencyKey, long amount) =>
            superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/leases/{leaseId}/deposits", new { idempotencyKey, amount, fundId });
    }

    [Fact]
    public async Task LeaseAndItsOccupantsCanBeChanged()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var setup = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));
        var leaseId = await ReadIdAsync(await CreateLeaseAsync(superAdmin, setup, setup.Lease));
        var leasePath = $"{setup.Path}/leases/{leaseId}";

        var coOccupantId = await ReadIdAsync(await AddCoOccupantAsync("Nguyễn Thị Hằng"));
        await AssertErrorAsync(await AddCoOccupantAsync("Người thứ ba"), HttpStatusCode.BadRequest, "INVALID_OCCUPANT_COUNT");
        var change = setup.Lease with { Rent = 2_600_000, OccupantCount = 3, StartDate = "2026-12-01", ElectricityReading = "1990.5", EndDate = null };
        (await superAdmin.SendAsync(HttpMethod.Put, leasePath, change)).EnsureSuccessStatusCode();

        var lease = (await superAdmin.GetJsonAsync(setup.RoomPath)).GetProperty("currentLease");
        Assert.Equal(2_600_000, lease.GetProperty("rent").GetInt64());
        Assert.Equal(JsonValueKind.Null, lease.GetProperty("endDate").ValueKind);
        Assert.Equal("1990.5", lease.GetProperty("latestReading").GetProperty("electricityReading").GetString());
        Assert.Equal("2026-12-01", lease.GetProperty("latestReading").GetProperty("readOn").GetString());
        Assert.Equal(coOccupantId, Assert.Single(lease.GetProperty("coOccupants").EnumerateArray()).GetProperty("id").GetInt64());

        (await superAdmin.SendAsync(HttpMethod.Delete, $"{leasePath}/occupants/{coOccupantId}")).EnsureSuccessStatusCode();

        // Bỏ tên khỏi phòng nhưng hồ sơ khách còn để tra cứu; người thêm hỏng thì không để lại hồ sơ
        Assert.Equal(
            0, (await superAdmin.GetJsonAsync(setup.RoomPath)).GetProperty("currentLease").GetProperty("coOccupants").GetArrayLength());
        Assert.Equal(2, (await superAdmin.GetJsonAsync($"{setup.Path}/tenants")).GetArrayLength());

        Task<HttpResponseMessage> AddCoOccupantAsync(string fullName) =>
            superAdmin.SendAsync(HttpMethod.Post, $"{setup.Path}/tenants", new { idempotencyKey = Guid.NewGuid().ToString(), fullName, coOccupantOfLeaseId = leaseId });
    }

    // PNT08, mục 17.8: khách, số và ảnh CCCD chỉ mở được trong đúng khu; danh sách và nhật ký không có số CCCD
    [Fact]
    public async Task TenantIdentityStaysInsideItsProperty()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var setup = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));
        var otherPropertyId = await CreatePropertyAsync(superAdmin);
        var (otherManager, _) = await _app.SignInNewManagerAsync(superAdmin, otherPropertyId);
        using var otherManagerScope = otherManager;
        var tenantPath = $"{setup.Path}/tenants/{setup.Lease.MainTenantId}";
        var photoPath = $"{tenantPath}/documents/FRONT";

        await AssertErrorAsync(await superAdmin.GetAsync(photoPath), HttpStatusCode.NotFound, "DOCUMENT_NOT_FOUND");
        (await superAdmin.SendBytesAsync(HttpMethod.Put, photoPath, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])).EnsureSuccessStatusCode();
        (await superAdmin.SendBytesAsync(HttpMethod.Put, photoPath, Jpeg)).EnsureSuccessStatusCode();

        var photo = await superAdmin.GetAsync(photoPath);
        Assert.Equal("image/jpeg", photo.Content.Headers.ContentType?.MediaType);
        Assert.True(photo.Headers.CacheControl?.NoStore);
        Assert.Equal(Jpeg, await photo.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Equal(IdNumber, (await superAdmin.GetJsonAsync(tenantPath)).GetProperty("idNumber").GetString());

        var ownPath = $"/api/rental/properties/{otherPropertyId}/tenants/{setup.Lease.MainTenantId}";
        await AssertErrorAsync(await otherManager.GetAsync(tenantPath), HttpStatusCode.NotFound, "PROPERTY_NOT_FOUND");
        await AssertErrorAsync(await otherManager.GetAsync(photoPath), HttpStatusCode.NotFound, "PROPERTY_NOT_FOUND");
        await AssertErrorAsync(await otherManager.GetAsync(ownPath), HttpStatusCode.NotFound, "TENANT_NOT_FOUND");
        await AssertErrorAsync(await otherManager.GetAsync($"{ownPath}/documents/FRONT"), HttpStatusCode.NotFound, "DOCUMENT_NOT_FOUND");
        await AssertErrorAsync(
            await otherManager.SendBytesAsync(HttpMethod.Put, $"{ownPath}/documents/FRONT", Jpeg), HttpStatusCode.NotFound, "TENANT_NOT_FOUND");

        (await superAdmin.SendAsync(HttpMethod.Put, tenantPath, new { fullName = "Võ Minh Khôi", idNumber = "079096009999" })).EnsureSuccessStatusCode();
        var listed = (await superAdmin.GetJsonAsync($"{setup.Path}/tenants")).GetRawText();
        var logs = (await superAdmin.GetJsonAsync($"{setup.Path}/audit-logs")).GetRawText();
        Assert.Contains("\"hasFrontPhoto\":true", listed, StringComparison.Ordinal);
        Assert.Contains("\"isIdNumberChanged\":true", logs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("07909600", listed + logs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PhotoMustBeASmallImage()
    {
        using var superAdmin = await _app.SignInSuperAdminAsync();
        var setup = await SetupAsync(superAdmin, await CreatePropertyAsync(superAdmin));
        var path = $"{setup.Path}/tenants/{setup.Lease.MainTenantId}/documents";
        byte[] threeMegabytes = [.. Jpeg, .. new byte[3 * 1024 * 1024]];

        await AssertErrorAsync(
            await superAdmin.SendBytesAsync(HttpMethod.Put, $"{path}/BACK", threeMegabytes), HttpStatusCode.BadRequest, "DOCUMENT_IMAGE_TOO_LARGE");
        await AssertErrorAsync(
            await superAdmin.SendBytesAsync(HttpMethod.Put, $"{path}/BACK", "<script>"u8.ToArray()), HttpStatusCode.BadRequest, "INVALID_DOCUMENT_IMAGE");
        await AssertErrorAsync(await superAdmin.SendBytesAsync(HttpMethod.Put, $"{path}/SIDE", Jpeg), HttpStatusCode.BadRequest, "INVALID_CHOICE");
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Phòng 104 trống, một khách và hợp đồng mẫu theo bản thiết kế PM07.</summary>
    private static async Task<LeaseSetup> SetupAsync(ApiTestClient client, long propertyId)
    {
        var path = $"/api/rental/properties/{propertyId}";
        var roomId = await ReadIdAsync(await CreateRoomAsync(client, propertyId, "104"));
        var tenantId = await ReadIdAsync(await client.SendAsync(
            HttpMethod.Post, $"{path}/tenants", new { idempotencyKey = Guid.NewGuid().ToString(), fullName = "Võ Minh Khôi", phone = "0909 123 412", birthDate = "1996-03-12", idNumber = IdNumber }));
        var cashFundId = (await client.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        var lease = new LeaseBody(
            NewKey(), tenantId, cashFundId, "2026-12-10", "2027-12-09", 2_500_000, 2_500_000, OccupantCount: 2, VehicleCount: 1, [], "2000", "50.0");
        return new LeaseSetup(path, roomId, lease);
    }

    private static Task<HttpResponseMessage> CreateLeaseAsync(ApiTestClient client, LeaseSetup setup, LeaseBody body) =>
        client.SendAsync(HttpMethod.Post, $"{setup.RoomPath}/leases", body);

    private static async Task<long> DepositHeldAsync(ApiTestClient client, LeaseSetup setup) =>
        (await client.GetJsonAsync(setup.RoomPath)).GetProperty("currentLease").GetProperty("depositHeld").GetInt64();

    private static async Task<long> CashBalanceAsync(ApiTestClient client, LeaseSetup setup) =>
        (await client.GetJsonAsync($"{setup.Path}/funds"))[0].GetProperty("balance").GetInt64();

    private static string NewKey() => Guid.NewGuid().ToString();

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(code, await ApiTestClient.ReadErrorCodeAsync(response));
        Assert.Equal(status, response.StatusCode);
    }

    private sealed record LeaseSetup(string Path, long RoomId, LeaseBody Lease)
    {
        public string RoomPath => $"{Path}/rooms/{RoomId}";
    }

    private sealed record LeaseBody(
        string IdempotencyKey,
        long MainTenantId,
        long? DepositFundId,
        string StartDate,
        string? EndDate,
        long Rent,
        long DepositAmount,
        int OccupantCount,
        int VehicleCount,
        long[] ServiceFeeIds,
        string ElectricityReading,
        string? WaterReading)
    {
        public long? DepositReceived { get; init; }

        public DateTimeOffset? DepositOccurredAt { get; init; }
    }
}
