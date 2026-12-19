using AppManagers.Host;
using AppManagers.Host.Commands;
using AppManagers.Infrastructure.Backup;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Security;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.IntegrationTests.Http;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Backup;
using AppManagers.Shared.Common;
using CarWash.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Rental.Infrastructure;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Backup;

/// <summary>
/// Lệnh import-backup (F51, NT28, NT29, NT31 phần máy chủ trống): tải file qua API từ một tiệm có dữ liệu, nạp vào
/// cơ sở dữ liệu mới bằng tài khoản ít quyền của app.
/// </summary>
public sealed partial class BackupImportTests(PostgreSqlFixture postgreSql, MigratedDatabaseFixture source)
    : IClassFixture<MigratedDatabaseFixture>
{
    private const string FilePassword = "mật khẩu file dài";

    // Ghi riêng ở máy chủ mới: phiên không có trong file, nhật ký có thêm dòng nạp, bộ đếm có id riêng
    private static readonly string[] ComparedSeparately =
        ["public.user_sessions", "public.audit_logs", "public.counters", "public.__EFMigrationsHistory"];

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

    [Fact]
    public async Task EmptyServerGetsEverythingAndKeepsCounting()
    {
        var file = await DownloadAsync("car-wash", "rental");
        var target = await CreateEmptyServerAsync();

        var result = await ImportAsync(target, "all", file);

        Assert.Equal(["car-wash", "rental"], result.Modules.Select(module => module.Module));
        await AssertSameDataAsync(target);
        Assert.Equal(
            ["IMPORT_CAR_WASH_BACKUP", "IMPORT_RENTAL_BACKUP"],
            await ListAsync(target, "SELECT action FROM audit_logs WHERE actor_type = 'ADMIN' AND action LIKE 'IMPORT%' ORDER BY id"));

        // NT28: đăng nhập bằng mật khẩu cũ, đơn mới có mã nối tiếp và mọi bảng nhận id mới không trùng
        await using var app = new RentalTestApp(target);
        using var superAdmin = await app.SignInSuperAdminAsync();
        var lastInvoice = await ScalarAsync(source, "SELECT last_value FROM counters WHERE prefix = 'HD'");
        var setup = await ReadSetupAsync(target);
        var invoice = await CheckoutAsync(
            superAdmin, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        Assert.Equal($"HD{lastInvoice + 1:D6}", invoice.GetProperty("invoiceCode").GetString());
        await RentalTestApp.CreatePropertyAsync(superAdmin);
    }

    // NT31: hai file riêng, thứ tự nào cũng đủ, kể cả khi đã đăng nhập xem phần nạp trước
    [Theory]
    [InlineData("car-wash", "rental")]
    [InlineData("rental", "car-wash")]
    public async Task TwoFilesFillTheServerInEitherOrder(string first, string second)
    {
        var (firstFile, secondFile) = await DownloadSeparatelyAsync(first, second);
        var target = await CreateEmptyServerAsync();

        await ImportAsync(target, first, firstFile);
        await using (var app = new RentalTestApp(target))
        {
            using var superAdmin = await app.SignInSuperAdminAsync();
        }

        var loginLogs = await ScalarAsync(target, "SELECT max(id) FROM audit_logs");
        await ImportAsync(target, second, secondFile);

        await AssertSameDataAsync(target, signedInBetween: true);
        Assert.Equal(1, await ScalarAsync(target, $"SELECT count(*) FROM audit_logs WHERE id = {loginLogs} AND action = 'LOGIN'"));
    }

    // NT31: file cả hai nạp được chỉ một phần; phần kia không có gì
    [Fact]
    public async Task OneModuleCanBeTakenFromTheCombinedFile()
    {
        var file = await DownloadAsync("car-wash", "rental");
        var target = await CreateEmptyServerAsync();

        await ImportAsync(target, "rental", file);

        Assert.Equal(0, await ScalarAsync(target, "SELECT count(*) FROM orders"));
        Assert.Equal(
            await ScalarAsync(source, "SELECT count(*) FROM rental.properties"),
            await ScalarAsync(target, "SELECT count(*) FROM rental.properties"));
    }

    // NT31: nạp cả hai mà một phần không được thì không phần nào đổi
    [Fact]
    public async Task NothingIsWrittenWhenOneModuleAlreadyHasData()
    {
        var file = await DownloadAsync("car-wash", "rental");
        var target = await CreateEmptyServerAsync();
        await ImportAsync(target, "rental", file);
        var before = await SnapshotAsync(target, ["public.audit_logs"]);

        await AssertRejectedAsync(target, "all", file, BackupImportErrors.ModuleNotEmptyCode);

        Assert.Equal(before, await SnapshotAsync(target, ["public.audit_logs"]));
        Assert.Equal(
            ["REJECT_CAR_WASH_BACKUP_IMPORT", "REJECT_RENTAL_BACKUP_IMPORT"],
            await ListAsync(target, "SELECT action FROM audit_logs WHERE action LIKE 'REJECT%' ORDER BY id"));
    }

    // NT29
    [Fact]
    public async Task UnusableFileIsRefusedWithItsReason()
    {
        var file = await DownloadAsync("rental");
        var target = await CreateEmptyServerAsync();
        var before = await SnapshotAsync(target, []);
        var damaged = file.ToArray();
        damaged[damaged.Length / 2] ^= 0xFF;

        await AssertRejectedAsync(target, "rental", file, BackupImportErrors.FileUnreadableCode, "mật khẩu khác hẳn");
        await AssertRejectedAsync(target, "rental", file[..^20], BackupImportErrors.FileUnreadableCode);
        await AssertRejectedAsync(target, "rental", file[..(file.Length / 2)], BackupImportErrors.FileUnreadableCode);
        await AssertRejectedAsync(target, "rental", damaged, BackupImportErrors.FileUnreadableCode);
        await AssertRejectedAsync(target, "rental", [1, 2, 3], BackupImportErrors.FileUnreadableCode);
        await AssertRejectedAsync(target, "all", file, BackupImportErrors.ModuleNotInFileCode);
        await AssertRejectedAsync(target, "khac", file, "UNKNOWN_MODULE");

        Assert.Equal(before, await SnapshotAsync(target, []));
    }

    [Fact]
    public async Task FileFromAnotherStructureIsRefused()
    {
        var file = await EncryptAsync("""
            {"format":"app-managers-backup","version":1,"createdAt":"2026-12-01T00:00:00Z","shopName":"Tiệm","shopCreatedAt":"2026-12-01T00:00:00Z","schemaVersion":"20200101000000_Old","appVersion":"1.2.3","modules":["rental"]}

            """);

        var error = await AssertRejectedAsync(await CreateEmptyServerAsync(), "rental", file, BackupImportErrors.SchemaMismatchCode);

        Assert.Contains("1.2.3", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ServerOfAnotherShopOrWithOtherAccountsIsRefused()
    {
        var file = await DownloadAsync("rental");
        var otherShop = await CreateEmptyServerAsync();
        await ExecuteAsync(otherShop, "INSERT INTO shop_settings (name, created_at, updated_at) VALUES ('Tiệm khác', now(), now())");
        var withAccount = await CreateEmptyServerAsync();
        await using (var auth = new AuthTestServices(withAccount))
        {
            await auth.CreateUserAsync();
        }

        await AssertRejectedAsync(otherShop, "rental", file, BackupImportErrors.ShopMismatchCode);
        await AssertRejectedAsync(withAccount, "rental", file, BackupImportErrors.AccountsMismatchCode);
    }

    // Tạo người dùng giữa hai lần nạp: số của người đó trùng số một người khác trong file sau
    [Fact]
    public async Task AccountCreatedBetweenTwoImportsIsRefused()
    {
        var (carWash, rental) = await DownloadSeparatelyAsync("car-wash", "rental");
        var target = await CreateEmptyServerAsync();
        await ImportAsync(target, "car-wash", carWash);
        var managerId = await ScalarAsync(source, "SELECT max(id) FROM users WHERE role = 'PROPERTY_MANAGER'");
        await ExecuteAsync(target, $"""
            INSERT INTO users (id, username, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
            VALUES ({managerId}, 'nguoi.moi', 'Mới', 'hash', 'CASHIER', 'ACTIVE', 0, now(), now())
            """);

        var error = await AssertRejectedAsync(target, "rental", rental, BackupImportErrors.AccountsMismatchCode);

        Assert.Contains("nguoi.moi", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, await ScalarAsync(target, "SELECT count(*) FROM rental.properties"));
    }

    // Quy tắc 6: tài khoản dùng chung giữ bản sửa mới hơn, và người bị đổi phải đăng nhập lại
    [Fact]
    public async Task SharedAccountKeepsTheNewerVersion()
    {
        var (carWash, rental) = await DownloadSeparatelyAsync("car-wash", "rental");
        var target = await CreateEmptyServerAsync();
        await ImportAsync(target, "car-wash", carWash);
        await using (var app = new RentalTestApp(target))
        {
            using var superAdmin = await app.SignInSuperAdminAsync();
        }

        await ExecuteAsync(target, "UPDATE users SET first_name = 'Cũ', updated_at = created_at - interval '1 day' WHERE role = 'SUPER_ADMIN'");
        var result = await ImportAsync(target, "rental", rental);

        Assert.Equal(1, result.Modules[0].UpdatedRows);
        Assert.Equal(0, await ScalarAsync(target, "SELECT count(*) FROM users WHERE first_name = 'Cũ'"));
        Assert.Equal(0, await ScalarAsync(target, "SELECT count(*) FROM user_sessions WHERE ended_at IS NULL"));
    }

    /// <summary>Mọi bảng của hai máy chủ giống hệt nhau; nhật ký và bộ đếm có đủ của máy chủ cũ.</summary>
    /// <param name="signedInBetween">Máy chủ mới có thêm một lần đăng nhập: thêm một thiết bị, giờ đăng nhập của một người mới hơn.</param>
    private async Task AssertSameDataAsync(MigratedDatabaseFixture target, bool signedInBetween = false)
    {
        string[] excluded = signedInBetween ? [.. ComparedSeparately, "public.users", "public.devices"] : ComparedSeparately;
        var expected = await SnapshotAsync(source, excluded);

        Assert.Equal(expected, await SnapshotAsync(target, excluded));
        Assert.All(["public.orders", "public.fund_entries", "public.stock_movements", "rental.tenant_documents"], table => Assert.NotEmpty(expected[table]));

        const string Accounts = "SELECT concat_ws('|', id, username, password_hash, role, status) FROM users ORDER BY id";
        Assert.Equal(await ListAsync(source, Accounts), await ListAsync(target, Accounts));

        const string Devices = "SELECT content::text FROM devices AS content";
        Assert.Empty((await ListAsync(source, Devices)).Except(await ListAsync(target, Devices)));

        // Tải file sau cùng mới ghi nhật ký tải, nên file không có các dòng tải của chính lần đó
        const string Logs = """
            SELECT concat_ws('|', created_at, user_id, action, entity_type, entity_id, old_values, new_values) FROM audit_logs
            WHERE action NOT LIKE '%BACKUP%' ORDER BY 1
            """;
        var logs = await ListAsync(target, Logs);
        Assert.Empty((await ListAsync(source, Logs)).Except(logs));
        Assert.Equal(logs.Count, logs.Distinct().Count());

        const string Counters = "SELECT concat_ws('|', prefix, last_value) FROM counters WHERE prefix <> 'TB' ORDER BY prefix";
        Assert.Equal(await ListAsync(source, Counters), await ListAsync(target, Counters));
    }

    /// <returns>Từng bảng ("schema.bảng") với mã của từng dòng, xếp cố định.</returns>
    private static async Task<Dictionary<string, List<string>>> SnapshotAsync(MigratedDatabaseFixture database, IReadOnlyList<string> excluded)
    {
        var tables = await ListAsync(
            database, "SELECT schemaname || '.' || tablename FROM pg_tables WHERE schemaname IN ('public', 'rental') ORDER BY 1");
        var snapshot = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var table in tables.Except(excluded))
        {
            var name = string.Join('.', table.Split('.').Select(part => $"\"{part}\""));
            snapshot[table] = await ListAsync(database, $"SELECT content::text FROM {name} AS content ORDER BY 1");
        }

        return snapshot;
    }

    private async Task<byte[]> DownloadAsync(params string[] modules)
    {
        await using var app = new RentalTestApp(source);
        using var superAdmin = await app.SignInSuperAdminAsync();
        await EnsureSourceHasDataAsync(app, superAdmin);
        return await DownloadAsync(superAdmin, modules);
    }

    /// <summary>Một lần đăng nhập cho cả hai file, để tiệm gốc không đổi giữa hai lần tải.</summary>
    private async Task<(byte[] First, byte[] Second)> DownloadSeparatelyAsync(string first, string second)
    {
        await using var app = new RentalTestApp(source);
        using var superAdmin = await app.SignInSuperAdminAsync();
        await EnsureSourceHasDataAsync(app, superAdmin);
        return (await DownloadAsync(superAdmin, first), await DownloadAsync(superAdmin, second));
    }

    private static async Task<byte[]> DownloadAsync(ApiTestClient superAdmin, params string[] modules)
    {
        var response = await superAdmin.SendAsync(
            HttpMethod.Post, "/api/backups/download", new { modules, currentPassword = AuthTestServices.Password, filePassword = FilePassword });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Một lần cho cả lớp: nhập kho, bán hàng, phiếu quỹ, khách thuê có ảnh CCCD, và người của từng phần.</summary>
    private async Task EnsureSourceHasDataAsync(RentalTestApp app, ApiTestClient superAdmin)
    {
        if (await ScalarAsync(source, "SELECT count(*) FROM shop_settings") > 0)
        {
            return;
        }

        await ExecuteAsync(source, "INSERT INTO shop_settings (name, created_at, updated_at) VALUES ('Tiệm \"thử\" \\ 1', now(), now())");
        await using var factory = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", source.AppConnectionString));
        var sales = new SalesTestClient(factory, app.Auth, source.ConnectionString);
        using var owner = await sales.SignInOwnerAsync();
        var setup = await sales.SetupAsync(owner);
        (await owner.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{setup.OilId}/start-stock-tracking")).EnsureSuccessStatusCode();
        (await owner.SendAsync(HttpMethod.Post, "/api/car-wash/stock-documents", new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            kind = "PURCHASE",
            supplierName = "Cửa hàng\tnhớt\nsố 1 \\",
            fundId = setup.AccountId,
            lines = new[] { new { productId = setup.OilId, quantity = "10", unitPrice = 200_000 } },
        })).EnsureSuccessStatusCode();
        await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)]));

        var propertyId = await RentalTestApp.CreatePropertyAsync(superAdmin);
        var (manager, _) = await app.SignInNewManagerAsync(superAdmin, propertyId);
        using var managerScope = manager;
        var path = $"/api/rental/properties/{propertyId}";
        var tenantId = await RentalTestApp.ReadIdAsync(await manager.SendAsync(
            HttpMethod.Post, $"{path}/tenants", new { idempotencyKey = Guid.NewGuid().ToString(), fullName = "Võ Minh Khôi" }));
        (await manager.SendBytesAsync(HttpMethod.Put, $"{path}/tenants/{tenantId}/documents/FRONT", Jpeg)).EnsureSuccessStatusCode();
        var fundId = (await manager.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        (await manager.SendAsync(HttpMethod.Post, $"{path}/fund-entries", new
        {
            idempotencyKey = Guid.NewGuid().ToString(), kind = "OTHER_IN", amount = 50_000, fundId, description = "Thu thử",
        })).EnsureSuccessStatusCode();
    }

    private async Task<MigratedDatabaseFixture> CreateEmptyServerAsync()
    {
        var database = new MigratedDatabaseFixture(postgreSql);
        await database.InitializeAsync();
        return database;
    }

    private static async Task<BackupImportResult> ImportAsync(
        MigratedDatabaseFixture target, string module, byte[] file, string password = FilePassword)
    {
        await using var services = CreateCommandServices(target);
        await using var scope = services.CreateAsyncScope();
        using var content = new MemoryStream(file);
        return await scope.ServiceProvider.GetRequiredService<BackupImportService>()
            .ImportIntoEmptyAsync(module, content, password, TestContext.Current.CancellationToken);
    }

    private static async Task<BusinessRuleException> AssertRejectedAsync(
        MigratedDatabaseFixture target, string module, byte[] file, string expectedCode, string password = FilePassword)
    {
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => ImportAsync(target, module, file, password));
        Assert.Equal(expectedCode, error.Code);
        return error;
    }

    private async Task<byte[]> EncryptAsync(string content)
    {
        await using var services = CreateCommandServices(source);
        using var file = new MemoryStream();
        await services.GetRequiredService<IFileEncryption>().EncryptAsync(
            async (plain, cancellationToken) =>
            {
                await using var gzip = new System.IO.Compression.GZipStream(plain, System.IO.Compression.CompressionLevel.Fastest, leaveOpen: true);
                await gzip.WriteAsync(System.Text.Encoding.UTF8.GetBytes(content), cancellationToken);
            },
            FilePassword,
            file,
            TestContext.Current.CancellationToken);
        return file.ToArray();
    }

    // Như Program.cs với lệnh import-backup: tài khoản ít quyền của app, người làm là ADMIN
    private static ServiceProvider CreateCommandServices(MigratedDatabaseFixture database) =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection([new("Backup:GpgPath", BackupFile.GpgPath)])
                .Build())
            .AddAppManagersPersistence(database.AppConnectionString)
            .AddCarWashInfrastructure()
            .AddRentalInfrastructure()
            .AddAppManagersSecurity()
            .AddBackup()
            .AddSharedUseCases()
            .AddSingleton<ICurrentUser>(new AdminCurrentUser())
            .BuildServiceProvider();

    private static async Task<Setup> ReadSetupAsync(MigratedDatabaseFixture database) => new(
        await ScalarAsync(database, "SELECT max(category_id) FROM products"),
        await ScalarAsync(database, "SELECT id FROM products WHERE name = 'Trọn gói 7'"),
        await ScalarAsync(database, "SELECT id FROM products WHERE name = 'Nhớt (lít)'"),
        await ScalarAsync(database, "SELECT id FROM funds WHERE kind = 'CASH'"),
        await ScalarAsync(database, "SELECT max(id) FROM payment_methods WHERE kind = 'CASH'"),
        await ScalarAsync(database, "SELECT max(id) FROM funds WHERE kind <> 'CASH'"),
        await ScalarAsync(database, "SELECT max(id) FROM payment_methods WHERE kind <> 'CASH'"));

    private static async Task<long> ScalarAsync(MigratedDatabaseFixture database, string sql) =>
        long.Parse((await ListAsync(database, sql)).Single(), System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<List<string>> ListAsync(MigratedDatabaseFixture database, string sql)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var rows = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            rows.Add(Convert.ToString(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture)!);
        }

        return rows;
    }

    private static async Task ExecuteAsync(MigratedDatabaseFixture database, string sql)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
