using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.IntegrationTests.Http;
using AppManagers.Shared.Backup;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Backup;

/// <summary>
/// Nút nạp ở M26 (F51, NT28, NT29, NT31 phần hệ thống đang chạy). Máy chủ "bị lùi" dựng bằng cách nạp file cũ vào máy chủ
/// trống; tiệm gốc bán tiếp rồi tải file mới.
/// </summary>
public sealed partial class BackupImportTests
{
    private const string ComparePath = "/api/backups/compare";
    private const string ImportPath = "/api/backups/import";
    private const string ShopName = "Tiệm \"thử\" \\ 1";

    [Fact]
    public async Task RolledBackServerCatchesUpWithTheNewerFile()
    {
        var target = await CreateRolledBackServerAsync();
        var newer = await ContinueAtSourceAndDownloadAsync();
        await using var app = new RentalTestApp(target);
        using var superAdmin = await app.SignInSuperAdminAsync();

        var modules = await CompareAsync(superAdmin, newer);
        Assert.All(modules.Values, module => Assert.Equal("FILE_NEWER", module.GetProperty("outcome").GetString()));
        Assert.Equal(1, GroupOf(modules["car-wash"], "orders").GetProperty("added").GetInt64());
        Assert.Equal(1, GroupOf(modules["rental"], "vouchers").GetProperty("added").GetInt64());
        Assert.Equal(["Người Mới"], Strings(modules["car-wash"], "addedAccounts"));

        var importId = Guid.NewGuid();
        await AssertImportedAsync(superAdmin, importId, newer, "car-wash", "rental");

        await AssertSameDataAsync(target, signedInBetween: true);
        Assert.Equal(0, await ScalarAsync(target, "SELECT count(*) FROM categories WHERE name = 'Sẽ xoá'"));

        // Quy tắc 5: mọi người đăng nhập lại, nhưng máy vừa nạp vẫn hỏi được kết quả
        Assert.Equal(HttpStatusCode.Unauthorized, (await superAdmin.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal("SUCCEEDED", await ReadStatusAsync(superAdmin, importId));
        Assert.Equal("NOT_IMPORTED", await ReadStatusAsync(superAdmin, Guid.NewGuid()));

        // NT28: đơn mới có mã nối tiếp
        using var again = await app.SignInSuperAdminAsync();
        var lastInvoice = await ScalarAsync(source, "SELECT last_value FROM counters WHERE prefix = 'HD'");
        Assert.Equal($"HD{lastInvoice + 1:D6}", await SellAsync(again, await ReadSetupAsync(target)));
        Assert.Equal("UP_TO_DATE", (await CompareAsync(again, await DownloadFromAsync(source)))["rental"].GetProperty("outcome").GetString());
    }

    // NT29, NT31: có đơn mới ở hệ thống thì rửa xe rẽ nhánh, nhà trọ vẫn nạp được và rửa xe không đổi
    [Fact]
    public async Task DivergedModuleIsRefusedWhileTheOtherStillImports()
    {
        var target = await CreateRolledBackServerAsync();
        var newer = await ContinueAtSourceAndDownloadAsync();
        await using var app = new RentalTestApp(target);
        using var superAdmin = await app.SignInSuperAdminAsync();
        var invoice = await SellAsync(superAdmin, await ReadSetupAsync(target));

        var modules = await CompareAsync(superAdmin, newer);
        Assert.Equal("DIVERGED", modules["car-wash"].GetProperty("outcome").GetString());
        Assert.Contains(invoice, Strings(GroupOf(modules["car-wash"], "orders"), "systemCodes"));
        Assert.Equal("FILE_NEWER", modules["rental"].GetProperty("outcome").GetString());

        // Nạp cả hai mà một phần không được thì không phần nào đổi
        string[] logsAndAccounts = ["public.audit_logs", "public.users", "public.user_sessions"];
        var before = await SnapshotAsync(target, logsAndAccounts);
        await AssertImportRefusedAsync(superAdmin, newer, BackupImportErrors.NotNewerCode, HttpStatusCode.Conflict, "car-wash", "rental");
        Assert.Equal(before, await SnapshotAsync(target, logsAndAccounts));

        await AssertImportedAsync(superAdmin, Guid.NewGuid(), newer, "rental");

        var after = await SnapshotAsync(target, logsAndAccounts);
        var expected = await SnapshotAsync(source, logsAndAccounts);
        Assert.All(after.Keys.Where(IsRental), table => Assert.Equal(expected[table], after[table]));

        // Bộ đếm có cả mã của khu trọ
        Assert.All(after.Keys.Where(table => !IsRental(table) && table != "public.counters"), table => Assert.Equal(before[table], after[table]));
        Assert.Equal(HttpStatusCode.OK, (await superAdmin.GetAsync("/api/auth/me")).StatusCode);

        static bool IsRental(string table) => table.StartsWith("rental.", StringComparison.Ordinal);
    }

    // NT29: file cũ hơn. Danh mục đã xoá sau khi tải file không được sống lại
    [Fact]
    public async Task OlderFileIsUpToDateEvenAfterSomethingWasDeleted()
    {
        await AddOldCategoryAsync();
        var older = await DownloadAsync("car-wash", "rental");
        await using var app = new RentalTestApp(source);
        using var superAdmin = await app.SignInSuperAdminAsync();

        // Như việc xoá diễn ra nhiều ngày sau file: giờ tạo của danh mục lùi lại so với mọi việc ghi sau đó
        await DeleteOldCategoryAsync(superAdmin);

        Assert.All((await CompareAsync(superAdmin, older)).Values, module => Assert.Equal("UP_TO_DATE", module.GetProperty("outcome").GetString()));
        await AssertImportRefusedAsync(superAdmin, older, BackupImportErrors.NotNewerCode, HttpStatusCode.Conflict, "car-wash");
        Assert.Equal(0, await ScalarAsync(source, "SELECT count(*) FROM categories WHERE name = 'Sẽ xoá'"));
    }

    // PF25: nhà trọ bị xoá kèm hoá đơn, phiếu. File mới hơn thì xoá theo, file cũ không làm nó sống lại,
    // còn máy chủ có phiếu mới ở nhà trọ khác thì vẫn là rẽ nhánh
    [Fact]
    public async Task DeletedPropertyIsRemovedWithItsBillsAndVouchers()
    {
        await DownloadAsync("rental");
        await using var sourceApp = new RentalTestApp(source);
        using var sourceAdmin = await sourceApp.SignInSuperAdminAsync();
        var (propertyId, code) = await CreatePropertyWithBillAndTransfersAsync(sourceAdmin);
        var older = await DownloadAsync(sourceAdmin, "car-wash", "rental");
        var (target, diverged) = (await CreateEmptyServerAsync(), await CreateEmptyServerAsync());
        await ImportAsync(target, "all", older);
        await ImportAsync(diverged, "all", older);

        await RentalTestApp.DeletePropertyPermanentlyAsync(sourceAdmin, propertyId, code);

        Assert.Equal("UP_TO_DATE", (await CompareAsync(sourceAdmin, older))["rental"].GetProperty("outcome").GetString());
        var newer = await DownloadAsync(sourceAdmin, "rental");

        await using (var app = new RentalTestApp(target))
        {
            using var superAdmin = await app.SignInSuperAdminAsync();
            Assert.Equal("FILE_NEWER", (await CompareAsync(superAdmin, newer))["rental"].GetProperty("outcome").GetString());
            await AssertImportedAsync(superAdmin, Guid.NewGuid(), newer, "rental");
            var (expected, actual) = (await SnapshotAsync(source, []), await SnapshotAsync(target, []));
            Assert.All(actual.Keys.Where(table => table.StartsWith("rental.", StringComparison.Ordinal)), table => Assert.Equal(expected[table], actual[table]));
            Assert.Equal(0, await ScalarAsync(target, $"SELECT count(*) FROM rental.properties WHERE id = {propertyId}"));
        }

        await using var divergedApp = new RentalTestApp(diverged);
        using var divergedAdmin = await divergedApp.SignInSuperAdminAsync();
        await ReceiveAsync(divergedAdmin, await ScalarAsync(source, "SELECT min(id) FROM rental.properties"));
        Assert.Equal("DIVERGED", (await CompareAsync(divergedAdmin, newer))["rental"].GetProperty("outcome").GetString());
    }

    /// <summary>Nhà trọ có hợp đồng, cọc, hoá đơn đã thu, chuyển quỹ trong nhà và sang nhà trọ đầu tiên.</summary>
    private async Task<(long Id, string Code)> CreatePropertyWithBillAndTransfersAsync(ApiTestClient superAdmin)
    {
        var code = RentalTestApp.NewPropertyCode();
        var propertyId = await ReadIdAsync(
            await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", RentalTestApp.PropertyBody(code)));
        var path = $"/api/rental/properties/{propertyId}";
        var roomId = await ReadIdAsync(await RentalTestApp.CreateRoomAsync(superAdmin, propertyId, "101"));
        var tenantId = await ReadIdAsync(await PostAsync("/tenants", new { idempotencyKey = NewKey(), fullName = "Đỗ Thị Mai" }));
        var cashId = (await superAdmin.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        var accountId = await ReadIdAsync(await PostAsync(
            "/funds", new { name = "Vietcombank", bankName = "Vietcombank", accountNumber = "0123456789", openingBalance = 0 }));
        var leaseId = await ReadIdAsync(await PostAsync($"/rooms/{roomId}/leases", new
        {
            idempotencyKey = NewKey(), mainTenantId = tenantId, depositFundId = cashId, startDate = "2026-11-01", rent = 2_000_000,
            depositAmount = 4_000_000, occupantCount = 1, vehicleCount = 0, electricityReading = "1250", waterReading = "87.5",
        }));
        await PostAsync("/bills", new
        {
            period = "2026-11",
            readings = new[] { new { leaseId, electricity = new { reading = "1350" }, water = new { reading = "91" } } },
        });
        await PostAsync($"/leases/{leaseId}/rent-receipts", new { idempotencyKey = NewKey(), amount = 500_000, fundId = cashId });
        var otherFundId = await ScalarAsync(source, "SELECT min(id) FROM rental.funds");
        foreach (var toFundId in new[] { accountId, otherFundId })
        {
            await PostAsync("/fund-entries", new
            {
                idempotencyKey = NewKey(), kind = "FUND_TRANSFER", amount = 100_000, fundId = cashId, toFundId, description = "Chuyển thử",
            });
        }

        return (propertyId, code);

        async Task<HttpResponseMessage> PostAsync(string subPath, object body) =>
            (await superAdmin.SendAsync(HttpMethod.Post, path + subPath, body)).EnsureSuccessStatusCode();
    }

    private static async Task ReceiveAsync(ApiTestClient superAdmin, long propertyId)
    {
        var path = $"/api/rental/properties/{propertyId}";
        var fundId = (await superAdmin.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/fund-entries", new
        {
            idempotencyKey = NewKey(), kind = "OTHER_IN", amount = 70_000, fundId, description = "Thu sau khi lùi",
        })).EnsureSuccessStatusCode();
    }

    private static string NewKey() => Guid.NewGuid().ToString();

    [Fact]
    public async Task WrongInputIsRefusedWithItsReason()
    {
        var target = await CreateRolledBackServerAsync();
        var newer = await ContinueAtSourceAndDownloadAsync();
        await using var app = new RentalTestApp(target);
        using var superAdmin = await app.SignInSuperAdminAsync();
        var (owner, _, _) = await app.SignInNewOwnerAsync();
        using var ownerScope = owner;

        await AssertImportRefusedAsync(superAdmin, newer, BackupImportErrors.WrongShopNameCode, HttpStatusCode.BadRequest, "Tiệm khác", ["rental"]);
        await AssertErrorAsync(superAdmin, newer, "CURRENT_PASSWORD_WRONG", currentPassword: "sai-mat-khau");
        await AssertErrorAsync(superAdmin, newer, BackupImportErrors.FileUnreadableCode, filePassword: "mật khẩu khác hẳn");
        await AssertErrorAsync(superAdmin, newer[..^20], BackupImportErrors.FileUnreadableCode);

        // NT27: vai trò khác gửi thẳng cũng bị từ chối
        Assert.Equal(HttpStatusCode.Forbidden, (await SendCompareAsync(owner, newer)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendImportAsync(owner, Guid.NewGuid(), newer, ShopName, "rental")).StatusCode);

        await ExecuteAsync(target, """
            INSERT INTO audit_logs (actor_type, action, entity_type, entity_id, created_at)
            VALUES ('ADMIN', 'RESET_RENTAL_TEST_DATA', 'shop_settings', 1, now() + interval '1 hour')
            """);
        var rental = (await CompareAsync(superAdmin, newer))["rental"];
        Assert.Equal("UNUSABLE", rental.GetProperty("outcome").GetString());
        Assert.Equal(BackupImportErrors.TestDataResetCode, rental.GetProperty("unusableReason").GetString());
        await AssertImportRefusedAsync(superAdmin, newer, BackupImportErrors.TestDataResetCode, HttpStatusCode.Conflict, "rental");
    }

    // Mục 4.11 bước 4, 5: đang nạp nhà trọ thì nhà trọ và tài khoản không ghi được, bán hàng vẫn chạy
    [Fact]
    public async Task WritesToTheModuleBeingImportedAreAskedToRetry()
    {
        await using var factory = new AppFactory().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:App", source.AppConnectionString));
        await using var app = new RentalTestApp(source);
        await DownloadAsync("rental");
        var username = (await ListAsync(source, "SELECT username FROM users WHERE role = 'SUPER_ADMIN'")).Single();
        using var superAdmin = new ApiTestClient(factory);
        await superAdmin.LoginAsync(username);
        var gate = factory.Services.GetRequiredService<BackupImportGate>();

        using (gate.Begin(Guid.NewGuid()))
        {
            await gate.CloseAsync([new BackupModule("rental", "", "", "", "")], TestContext.Current.CancellationToken);

            var blocked = await superAdmin.SendAsync(HttpMethod.Post, "/api/rental/admin/properties", new { });
            Assert.Equal(HttpStatusCode.ServiceUnavailable, blocked.StatusCode);
            Assert.Equal(BackupImportErrors.ImportRunningCode, await ApiTestClient.ReadErrorCodeAsync(blocked));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await superAdmin.SendAsync(HttpMethod.Post, "/api/users", new { })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await superAdmin.GetAsync("/api/rental/admin/properties")).StatusCode);
            await CreateCategoryAsync(superAdmin);
        }

        Assert.NotEqual(HttpStatusCode.ServiceUnavailable, (await superAdmin.SendAsync(HttpMethod.Post, "/api/users", new { })).StatusCode);
    }

    [Fact]
    public async Task ClosingTheGateWaitsForWritesInProgress()
    {
        var gate = new BackupImportGate();
        var write = gate.TryEnterWrite("car-wash");
        Assert.NotNull(write);
        using var running = gate.Begin(Guid.NewGuid());

        var closing = gate.CloseAsync([new BackupModule("car-wash", "", "", "", "")], TestContext.Current.CancellationToken);

        Assert.False(closing.IsCompleted);
        Assert.Null(gate.TryEnterWrite("car-wash"));
        write.Dispose();
        await closing;
    }

    private async Task<MigratedDatabaseFixture> CreateRolledBackServerAsync()
    {
        await AddOldCategoryAsync();
        await AddOldEmptyPropertyAsync();
        await using (var app = new RentalTestApp(source))
        {
            using var superAdmin = await app.SignInSuperAdminAsync();
            await SetDefaultAccountAsync(superAdmin, await ReadIdAsync(
                await superAdmin.SendAsync(HttpMethod.Post, "/api/car-wash/funds", new { name = $"TK {Guid.NewGuid():N}"[..20] })));
        }

        var older = await DownloadAsync("car-wash", "rental");
        var target = await CreateEmptyServerAsync();
        await ImportAsync(target, "all", older);
        return target;
    }

    /// <summary>
    /// Việc xảy ra sau thời điểm máy chủ bị lùi: bán thêm, đổi giá, đổi tài khoản mặc định (chỉ một dòng được là mặc định),
    /// xoá một danh mục, xoá một nhà trọ trống, thêm người dùng, thay ảnh CCCD, thêm phiếu thu nhà trọ.
    /// </summary>
    private async Task<byte[]> ContinueAtSourceAndDownloadAsync()
    {
        await using var app = new RentalTestApp(source);
        using var superAdmin = await app.SignInSuperAdminAsync();
        var setup = await ReadSetupAsync(source);
        await SellAsync(superAdmin, setup);

        // Tài khoản có số nhỏ thành mặc định: nạp theo thứ tự số thì vướng tài khoản cũ còn là mặc định
        await SetDefaultAccountAsync(superAdmin, await ScalarAsync(source, "SELECT min(id) FROM funds WHERE kind <> 'CASH'"));
        await DeleteOldCategoryAsync(superAdmin);
        var emptyPropertyId = await ScalarAsync(source, "SELECT id FROM rental.properties WHERE code = 'ZZZZ'");
        await RentalTestApp.DeletePropertyPermanentlyAsync(superAdmin, emptyPropertyId, "ZZZZ");
        (await superAdmin.SendAsync(
            HttpMethod.Post,
            "/api/users",
            new { username = $"moi{Guid.NewGuid():N}"[..20], lastName = "Người", firstName = "Mới", role = "CASHIER", password = AuthTestServices.Password }))
            .EnsureSuccessStatusCode();

        var propertyId = await ScalarAsync(source, "SELECT min(id) FROM rental.properties");
        var tenantId = await ScalarAsync(source, $"SELECT min(id) FROM rental.tenants WHERE property_id = {propertyId}");
        var path = $"/api/rental/properties/{propertyId}";
        (await superAdmin.SendBytesAsync(HttpMethod.Put, $"{path}/tenants/{tenantId}/documents/FRONT", [.. Jpeg, 9])).EnsureSuccessStatusCode();
        var fundId = (await superAdmin.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/fund-entries", new
        {
            idempotencyKey = Guid.NewGuid().ToString(), kind = "OTHER_IN", amount = 70_000, fundId, description = "Thu sau khi lùi",
        })).EnsureSuccessStatusCode();
        await TrashOldInvoicesAsync(superAdmin);
        return await DownloadAsync(superAdmin, "car-wash", "rental");
    }

    /// <summary>F54, PF26: hoá đơn máy chủ bị lùi cũng có; nạp thì bên đó cũng vào Thùng rác cùng phiếu.</summary>
    private async Task TrashOldInvoicesAsync(ApiTestClient superAdmin)
    {
        var orderId = await ScalarAsync(source, "SELECT min(id) FROM orders WHERE status = 'COMPLETED' AND trash_entry_id IS NULL AND debt_amount = 0");
        var invoiceCode = (await superAdmin.GetJsonAsync($"{OrdersPath}/{orderId}")).GetProperty("invoiceCode").GetString();
        (await TrashTestClient.DeleteAsync(superAdmin, TrashTestClient.CarWashTrash, "INVOICE", orderId)).EnsureSuccessStatusCode();

        // Hoá đơn khác đã xoá hẳn: máy chủ bị lùi còn đủ các dòng của nó, nạp thì phải xoá theo, không coi là thiếu
        var purged = await SellAsync(superAdmin, await ReadSetupAsync(source));
        (await TrashTestClient.DeleteAsync(
            superAdmin, TrashTestClient.CarWashTrash, "INVOICE", await ScalarAsync(source, $"SELECT id FROM orders WHERE invoice_code = '{purged}'"))).EnsureSuccessStatusCode();
        (await TrashTestClient.PurgeAsync(superAdmin, TrashTestClient.CarWashTrash, purged)).EnsureSuccessStatusCode();
        (await TrashTestClient.PurgeAsync(superAdmin, TrashTestClient.CarWashTrash, invoiceCode!)).EnsureSuccessStatusCode();
    }

    /// <summary>Danh mục có từ lâu, để việc xoá nó không nằm sát giờ tạo file.</summary>
    private async Task AddOldCategoryAsync()
    {
        await DownloadAsync("rental");
        await ExecuteAsync(source, """
            INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at)
            SELECT 'Sẽ xoá', 900, false, 'CAR_WASH', now() - interval '3 days', now() - interval '3 days'
            WHERE NOT EXISTS (SELECT 1 FROM categories WHERE name = 'Sẽ xoá')
            """);
    }

    // PF25: nhà trọ trống có từ lâu kèm quỹ tiền mặt, để file mới hơn mang theo việc xoá hẳn nó
    private Task AddOldEmptyPropertyAsync() =>
        ExecuteAsync(source, """
            WITH property AS (
                INSERT INTO rental.properties (code, name, electricity_price, water_pricing, water_price, created_at, updated_at)
                SELECT 'ZZZZ', 'Khu trống', 0, 'PER_ROOM', 0, now() - interval '3 days', now() - interval '3 days'
                WHERE NOT EXISTS (SELECT 1 FROM rental.properties WHERE code = 'ZZZZ')
                RETURNING id)
            INSERT INTO rental.funds (property_id, name, kind, is_active, opening_balance, start_date, created_at, updated_at)
            SELECT id, 'Tiền mặt', 'CASH', true, 0, current_date, now() - interval '3 days', now() - interval '3 days' FROM property
            """);

    private async Task DeleteOldCategoryAsync(ApiTestClient superAdmin)
    {
        var categoryId = await ScalarAsync(source, "SELECT id FROM categories WHERE name = 'Sẽ xoá'");
        (await TrashTestClient.DeleteAsync(superAdmin, TrashTestClient.CarWashTrash, "CATEGORY", categoryId)).EnsureSuccessStatusCode();
        (await TrashTestClient.PurgeAsync(superAdmin, TrashTestClient.CarWashTrash, "Sẽ xoá")).EnsureSuccessStatusCode();
    }

    private static async Task SetDefaultAccountAsync(ApiTestClient superAdmin, long fundId) =>
        (await superAdmin.SendAsync(HttpMethod.Post, $"/api/car-wash/funds/{fundId}/set-default")).EnsureSuccessStatusCode();

    private static async Task<string> SellAsync(ApiTestClient client, Setup setup) =>
        (await CheckoutAsync(client, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)])))
            .GetProperty("invoiceCode").GetString()!;

    private static async Task<byte[]> DownloadFromAsync(MigratedDatabaseFixture database)
    {
        await using var app = new RentalTestApp(database);
        using var superAdmin = await app.SignInSuperAdminAsync();
        return await DownloadAsync(superAdmin, "car-wash", "rental");
    }

    private static async Task<Dictionary<string, JsonElement>> CompareAsync(ApiTestClient client, byte[] file)
    {
        var response = await SendCompareAsync(client, file);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == HttpStatusCode.OK, text);
        var comparison = JsonSerializer.Deserialize<JsonElement>(text);
        Assert.Equal(ShopName, comparison.GetProperty("shopName").GetString());
        return comparison.GetProperty("modules").EnumerateArray().ToDictionary(module => module.GetProperty("module").GetString()!);
    }

    private static Task<HttpResponseMessage> SendCompareAsync(
        ApiTestClient client, byte[] file, string currentPassword = AuthTestServices.Password, string filePassword = FilePassword) =>
        client.SendFileAsync(ComparePath, new { currentPassword, filePassword }, file);

    private static Task<HttpResponseMessage> SendImportAsync(
        ApiTestClient client, Guid importId, byte[] file, string shopName, params string[] modules) =>
        client.SendFileAsync(
            ImportPath, new { importId, modules, shopName, currentPassword = AuthTestServices.Password, filePassword = FilePassword }, file);

    private static async Task AssertImportedAsync(ApiTestClient client, Guid importId, byte[] file, params string[] modules)
    {
        var response = await SendImportAsync(client, importId, file, ShopName, modules);
        Assert.True(
            response.StatusCode == HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private static Task AssertImportRefusedAsync(
        ApiTestClient client, byte[] file, string expectedCode, HttpStatusCode expectedStatus, params string[] modules) =>
        AssertImportRefusedAsync(client, file, expectedCode, expectedStatus, ShopName, modules);

    private static async Task AssertImportRefusedAsync(
        ApiTestClient client, byte[] file, string expectedCode, HttpStatusCode expectedStatus, string shopName, string[] modules)
    {
        var importId = Guid.NewGuid();
        var response = await SendImportAsync(client, importId, file, shopName, modules);
        Assert.Equal((expectedStatus, expectedCode), (response.StatusCode, await ApiTestClient.ReadErrorCodeAsync(response)));
        Assert.Equal("NOT_IMPORTED", await ReadStatusAsync(client, importId));
    }

    private static async Task AssertErrorAsync(
        ApiTestClient client,
        byte[] file,
        string expectedCode,
        string currentPassword = AuthTestServices.Password,
        string filePassword = FilePassword)
    {
        var response = await SendCompareAsync(client, file, currentPassword, filePassword);
        Assert.Equal((HttpStatusCode.BadRequest, expectedCode), (response.StatusCode, await ApiTestClient.ReadErrorCodeAsync(response)));
    }

    private static async Task<string?> ReadStatusAsync(ApiTestClient client, Guid importId) =>
        (await client.GetJsonAsync($"/api/backups/imports/{importId}")).GetProperty("status").GetString();

    private static JsonElement GroupOf(JsonElement module, string name) =>
        module.GetProperty("groups").EnumerateArray().Single(group => group.GetProperty("name").GetString() == name);

    private static IEnumerable<string?> Strings(JsonElement element, string property) =>
        element.GetProperty(property).EnumerateArray().Select(value => value.GetString());
}
