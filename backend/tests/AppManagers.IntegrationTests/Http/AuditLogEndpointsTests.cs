using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Records;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Xem nhật ký qua HTTP (F36, M20, T31): chỉ cấp cao nhất, mới nhất trước, lọc theo ngày giờ Việt Nam và người.</summary>
public sealed class AuditLogEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public AuditLogEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    // "Xem thêm" lấy tiếp theo id, nên không trùng, không sót dòng nào
    [Fact]
    public async Task PagesCoverEveryLogOnceNewestFirst()
    {
        var (reader, ownerId) = await SignInReaderAsync();
        var at = new DateTimeOffset(2027, 1, 10, 3, 0, 0, TimeSpan.Zero);
        await AddLogsAsync(Enumerable.Range(0, 120).Select(index => UserLog(ownerId, at + TimeSpan.FromMinutes(index))));

        var ids = new List<long>();
        var pageSizes = new List<int>();
        string? before = null;
        do
        {
            var page = await reader.GetJsonAsync($"/api/audit-logs?userId={ownerId}{(before is null ? "" : $"&before={before}")}");
            var items = page.GetProperty("items").EnumerateArray().ToList();
            pageSizes.Add(items.Count);
            ids.AddRange(items.Select(item => item.GetProperty("id").GetInt64()));
            before = page.GetProperty("nextBefore").ValueKind == JsonValueKind.Null ? null : page.GetProperty("nextBefore").GetInt64().ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        while (before is not null);

        // 120 dòng thêm vào và một dòng LOGIN khi chủ tiệm đăng nhập (mục 11.5)
        Assert.Equal([50, 50, 21], pageSizes);
        Assert.Equal(121, ids.Distinct().Count());
        Assert.Equal(ids.OrderDescending(), ids);
    }

    // 16:59 UTC ngày 4 là 23:59 ngày 4 giờ Việt Nam; 17:00 UTC là 00:00 ngày 5 (mục 16.2)
    [Fact]
    public async Task DateFilterSplitsDaysAtMidnightVietnamTime()
    {
        var (reader, ownerId) = await SignInReaderAsync();
        await AddLogsAsync([
            UserLog(ownerId, new DateTimeOffset(2028, 3, 4, 16, 59, 0, TimeSpan.Zero), action: "LATE_ON_THE_4TH"),
            UserLog(ownerId, new DateTimeOffset(2028, 3, 4, 17, 0, 0, TimeSpan.Zero), action: "EARLY_ON_THE_5TH"),
            UserLog(ownerId, new DateTimeOffset(2028, 3, 5, 16, 59, 0, TimeSpan.Zero), action: "LATE_ON_THE_5TH"),
            UserLog(ownerId, new DateTimeOffset(2028, 3, 5, 17, 0, 0, TimeSpan.Zero), action: "EARLY_ON_THE_6TH"),
        ]);

        var page = await reader.GetJsonAsync("/api/audit-logs?from=2028-03-05&to=2028-03-05");

        var actions = page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("action").GetString());
        Assert.Equal(["LATE_ON_THE_5TH", "EARLY_ON_THE_5TH"], actions);
    }

    [Fact]
    public async Task EntryHasTheFullNameAndValuesAsObjects()
    {
        var (reader, ownerId) = await SignInReaderAsync();
        await AddLogsAsync([
            AuditLog.Create(ActorType.User, ownerId, "UPDATE_SHOP_SETTINGS", "shop_settings", 1, """{"name":"Cũ"}""", """{"name":"Mới"}""", new DateTimeOffset(2029, 5, 1, 3, 0, 0, TimeSpan.Zero)),
            AuditLog.Create(ActorType.Admin, null, "RESET_PASSWORD", "users", ownerId, null, null, new DateTimeOffset(2029, 5, 1, 4, 0, 0, TimeSpan.Zero)),
        ]);

        var items = (await reader.GetJsonAsync("/api/audit-logs?from=2029-05-01&to=2029-05-01")).GetProperty("items").EnumerateArray().ToList();

        Assert.Equal("ADMIN", items[0].GetProperty("actorType").GetString());
        Assert.Equal(JsonValueKind.Null, items[0].GetProperty("userFullName").ValueKind);
        Assert.Equal("USER", items[1].GetProperty("actorType").GetString());
        Assert.Equal("Nguyễn Thử", items[1].GetProperty("userFullName").GetString());
        Assert.Equal("Cũ", items[1].GetProperty("oldValues").GetProperty("name").GetString());
        Assert.Equal("Mới", items[1].GetProperty("newValues").GetProperty("name").GetString());
    }

    [Fact]
    public async Task UserFilterHidesOtherUsersLogs()
    {
        var (reader, ownerId) = await SignInReaderAsync();
        var otherUserId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());
        var at = new DateTimeOffset(2030, 2, 1, 3, 0, 0, TimeSpan.Zero);
        await AddLogsAsync([
            UserLog(ownerId, at, action: "BY_OWNER"),
            UserLog(otherUserId, at + TimeSpan.FromMinutes(1), action: "BY_OTHER"),
        ]);

        var page = await reader.GetJsonAsync($"/api/audit-logs?from=2030-02-01&to=2030-02-01&userId={ownerId}");

        var actions = page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("action").GetString());
        Assert.Equal(["BY_OWNER"], actions);
    }

    // Tìm không dấu, theo việc, tên người và giá trị; không khớp tên trường (openingBalance có "lan") hay id nội bộ
    [Theory]
    [InlineData("search=nhot%20may", "CREATE_PRODUCT")]
    [InlineData("search=NHỚT", "CREATE_PRODUCT")]
    [InlineData("search=280.000", "CREATE_PRODUCT")]
    [InlineData("search=77123", "")]
    [InlineData("search=lan", "")]
    [InlineData("search=100%25", "")]
    [InlineData("search=binh%20dang", "LOCK_USER")]
    [InlineData("search=nguyen%20thu", "LOCK_USER,UPDATE_FUND,CREATE_PRODUCT")]
    [InlineData("search=quy&action=UPDATE_FUND&action=CREATE_FUND", "UPDATE_FUND")]
    [InlineData("search=%20.%20", "LOCK_USER,UPDATE_FUND,CREATE_PRODUCT")]
    public async Task SearchMatchesActionsPeopleAndShownValues(string query, string expectedActions)
    {
        var (reader, ownerId) = await SignInReaderAsync();
        var lockedUserId = await _auth.FindUserIdAsync(await _auth.CreateUserAsync());
        await _auth.QueryAsync(dbContext => dbContext.Set<User>()
            .Where(user => user.Id == lockedUserId)
            .ExecuteUpdateAsync(
                user => user.SetProperty(row => row.LastName, "Bình").SetProperty(row => row.FirstName, "Đặng"),
                TestContext.Current.CancellationToken));
        var at = new DateTimeOffset(2031, 4, 1, 3, 0, 0, TimeSpan.Zero);
        await AddLogsAsync([
            AuditLog.Create(ActorType.User, ownerId, "CREATE_PRODUCT", "products", 5, null, """{"name":"Nhớt Máy","salePrice":280000,"categoryId":77123}""", at),
            AuditLog.Create(ActorType.User, ownerId, "UPDATE_FUND", "funds", 1, """{"openingBalance":1}""", """{"openingBalance":2}""", at + TimeSpan.FromMinutes(1)),
            AuditLog.Create(ActorType.User, ownerId, "LOCK_USER", "users", lockedUserId, null, null, at + TimeSpan.FromMinutes(2)),
        ]);

        var page = await reader.GetJsonAsync($"/api/audit-logs?from=2031-04-01&to=2031-04-01&userId={ownerId}&{query}");

        var actions = page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("action").GetString());
        Assert.Equal(expectedActions, string.Join(',', actions));
    }

    // Nhật ký ở M20 không lẫn việc quản lý khu làm và dòng về tài khoản ngoài tiệm
    [Fact]
    public async Task ShopLogLeavesOutAccountsOutsideTheShop()
    {
        var (reader, ownerId) = await SignInReaderAsync();
        var managerName = await _auth.CreateUserAsync();
        await _auth.SetRoleAsync(managerName, UserRole.PropertyManager);
        var managerId = await _auth.FindUserIdAsync(managerName);
        var at = new DateTimeOffset(2030, 3, 1, 3, 0, 0, TimeSpan.Zero);
        await AddLogsAsync([
            UserLog(ownerId, at, action: "BY_OWNER"),
            UserLog(managerId, at + TimeSpan.FromMinutes(1), action: "BY_MANAGER"),
            AuditLog.Create(ActorType.User, ownerId, "ABOUT_MANAGER", "users", managerId, null, null, at + TimeSpan.FromMinutes(2)),
        ]);

        var page = await reader.GetJsonAsync("/api/audit-logs?from=2030-03-01&to=2030-03-01");

        var actions = page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("action").GetString());
        Assert.Equal(["BY_OWNER"], actions);
    }

    // Ngày nhỏ nhất, lớn nhất không có nửa đêm kế tiếp hay trước đó: coi như không giới hạn, không lỗi 500
    [Theory]
    [InlineData("from=0001-01-01")]
    [InlineData("to=9999-12-31")]
    public async Task ExtremeDatesMeanNoBound(string query)
    {
        var (reader, _) = await SignInReaderAsync();

        var response = await reader.GetAsync($"/api/audit-logs?{query}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task StartDateAfterEndDateIsRejected()
    {
        var (reader, _) = await SignInReaderAsync();

        var response = await reader.GetAsync("/api/audit-logs?from=2026-12-06&to=2026-12-05");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_DATE_RANGE", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Bảng 2.2 (1.46): chủ tiệm cũng không xem được nhật ký
    [Theory]
    [InlineData(UserRole.Owner)]
    [InlineData(UserRole.Cashier)]
    public async Task OnlySuperAdminReadsTheAuditLog(UserRole role)
    {
        var username = await _auth.CreateUserAsync();
        await _auth.SetRoleAsync(username, role);
        using var client = new ApiTestClient(_app);
        await client.LoginAsync(username);

        var response = await client.GetAsync("/api/audit-logs");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static AuditLog UserLog(long userId, DateTimeOffset createdAt, string action = "UPDATE_USER") =>
        AuditLog.Create(ActorType.User, userId, action, "users", userId, null, null, createdAt);

    private Task<int> AddLogsAsync(IEnumerable<AuditLog> logs) =>
        _auth.QueryAsync(dbContext =>
        {
            dbContext.AddRange(logs);
            return dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

    /// <summary>Một chủ tiệm mới đã đăng nhập, và cấp cao nhất để đọc nhật ký. Mỗi cơ sở dữ liệu chỉ có một cấp cao nhất.</summary>
    private async Task<(ApiTestClient Reader, long OwnerId)> SignInReaderAsync()
    {
        var ownerName = await _auth.CreateUserAsync();
        using (var owner = new ApiTestClient(_app))
        {
            await owner.LoginAsync(ownerName);
        }

        var readerName = await _auth.QueryAsync(dbContext => dbContext.Set<User>()
            .Where(user => user.Role == UserRole.SuperAdmin)
            .Select(user => user.Username)
            .SingleOrDefaultAsync(TestContext.Current.CancellationToken));
        if (readerName is null)
        {
            readerName = await _auth.CreateUserAsync();
            await _auth.SetRoleAsync(readerName, UserRole.SuperAdmin);
        }

        var reader = new ApiTestClient(_app);
        await reader.LoginAsync(readerName);
        return (reader, await _auth.FindUserIdAsync(ownerName));
    }
}
