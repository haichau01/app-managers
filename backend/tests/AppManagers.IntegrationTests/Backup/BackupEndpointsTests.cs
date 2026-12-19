using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.IntegrationTests.Http;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Backup;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AppManagers.IntegrationTests.Backup;

/// <summary>Cấp cao nhất tải bản sao lưu (F50, NT27, phần tải của NT31) với PostgreSQL và gpg thật.</summary>
public sealed class BackupEndpointsTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string DownloadPath = "/api/backups/download";
    private const string LastDownloadsPath = "/api/backups/last-downloads";
    private const string FilePassword = "mật khẩu file dài";

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

    private readonly RentalTestApp _app = new(database);

    [Fact]
    public async Task DownloadedFileHoldsEveryRowOfBothModules()
    {
        using var superAdmin = await SignInWithDataAsync();

        var file = await DownloadAsync(superAdmin, ["car-wash", "rental"], "ca-hai");

        Assert.Equal("app-managers-backup", file.Header.GetProperty("format").GetString());
        Assert.Equal("Tiệm \"thử\" \\ 1", file.Header.GetProperty("shopName").GetString());
        Assert.Equal(["car-wash", "rental"], file.Header.GetProperty("modules").EnumerateArray().Select(module => module.GetString()));
        Assert.EndsWith("AddTenantIdempotencyKey", file.Header.GetProperty("schemaVersion").GetString(), StringComparison.Ordinal);
        Assert.Equal(
            file.Tables.Values.Select(rows => (long)rows.Count),
            file.Footer.GetProperty("rowCounts").EnumerateArray().Select(count => count.GetInt64()));

        // Bảng của riêng một phần phải đủ dòng; bốn bảng dùng chung được kiểm tra ở test sau
        string[] shared = ["\"public\".\"shop_settings\"", "\"public\".\"users\"", "\"public\".\"counters\"", "\"public\".\"audit_logs\""];
        foreach (var (key, rows) in file.Tables.Where(table => !shared.Contains(table.Key.Split('|')[1])))
        {
            Assert.Equal((key, await ScalarAsync($"SELECT count(*) FROM {key.Split('|')[1]}")), (key, (long)rows.Count));
        }

        Assert.NotEmpty(file.Rows("car-wash", "\"public\".\"categories\""));
        Assert.Contains(
            file.Rows("rental", "\"rental\".\"tenant_documents\""),
            row => row.Contains(Convert.ToHexString(Jpeg), StringComparison.OrdinalIgnoreCase));
        Assert.Equal(
            await ScalarAsync("SELECT count(*) FROM counters"),
            file.Rows("car-wash", "\"public\".\"counters\"").Count + file.Rows("rental", "\"public\".\"counters\"").Count);
    }

    // NT31: file một phần không có dữ liệu phần kia, nhưng đủ tài khoản để tự nạp được
    [Fact]
    public async Task SingleModuleFileLeavesOutTheOtherModule()
    {
        using var superAdmin = await SignInWithDataAsync();
        var propertyId = await RentalTestApp.CreatePropertyAsync(superAdmin);
        var (manager, managerId) = await _app.SignInNewManagerAsync(superAdmin, propertyId);
        using var managerScope = manager;
        var (cashier, cashierId, cashierName) = await _app.SignInNewOwnerAsync();
        using var cashierScope = cashier;
        await _app.Auth.MakeCashierAsync(cashierName);

        var carWash = await DownloadAsync(superAdmin, ["car-wash"], "rua-xe");
        var rental = await DownloadAsync(superAdmin, ["rental"], "nha-tro");

        Assert.DoesNotContain(carWash.Tables.Keys, table => table.Contains("\"rental\"", StringComparison.Ordinal));
        Assert.All(rental.Tables.Keys, table => Assert.StartsWith("rental|", table, StringComparison.Ordinal));
        Assert.Contains(cashierId, UserIds(carWash, "car-wash"));
        Assert.DoesNotContain(managerId, UserIds(carWash, "car-wash"));
        Assert.Contains(managerId, UserIds(rental, "rental"));
        Assert.DoesNotContain(cashierId, UserIds(rental, "rental"));
    }

    // Chủ tiệm không thuộc phòng trọ, nhưng có tên trong phiếu thì file nhà trọ phải có tài khoản đó
    [Fact]
    public async Task PersonNamedInRentalDataIsInTheRentalFile()
    {
        using var superAdmin = await SignInWithDataAsync();
        var propertyId = await RentalTestApp.CreatePropertyAsync(superAdmin);
        var (owner, ownerId, _) = await _app.SignInNewOwnerAsync();
        using var ownerScope = owner;
        (await RentalTestApp.AssignOwnerAsync(superAdmin, ownerId, propertyId)).EnsureSuccessStatusCode();

        var rental = await DownloadAsync(superAdmin, ["rental"], "nha-tro");

        Assert.Contains(ownerId, UserIds(rental, "rental"));
    }

    [Fact]
    public async Task DownloadIsLoggedPerModule()
    {
        using var superAdmin = await SignInWithDataAsync();
        var rentalBefore = await ScalarAsync("SELECT count(*) FROM audit_logs WHERE action = 'DOWNLOAD_RENTAL_BACKUP'");

        await DownloadAsync(superAdmin, ["car-wash"], "rua-xe");

        var lastDownloads = (await superAdmin.GetJsonAsync(LastDownloadsPath)).EnumerateArray().ToList();
        Assert.Equal(["car-wash", "rental"], lastDownloads.Select(download => download.GetProperty("module").GetString()));
        Assert.NotEqual(JsonValueKind.Null, lastDownloads[0].GetProperty("downloadedAt").ValueKind);
        Assert.Equal("Nguyễn Thử", lastDownloads[0].GetProperty("downloadedBy").GetString());
        Assert.Equal(rentalBefore, await ScalarAsync("SELECT count(*) FROM audit_logs WHERE action = 'DOWNLOAD_RENTAL_BACKUP'"));
    }

    [Fact]
    public async Task FileDoesNotOpenWithAnotherPasswordOrWhenCutShort()
    {
        using var superAdmin = await SignInWithDataAsync();
        var response = await SendDownloadAsync(superAdmin, ["car-wash"]);
        var file = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);

        Assert.NotEqual(0, (await BackupFile.DecryptAsync(file, "mật khẩu khác hẳn")).ExitCode);
        Assert.NotEqual(0, (await BackupFile.DecryptAsync(file[..^20], FilePassword)).ExitCode);
    }

    [Fact]
    public async Task WrongInputIsRejectedBeforeAnythingIsSent()
    {
        using var superAdmin = await SignInWithDataAsync();
        var logsBefore = await ScalarAsync("SELECT count(*) FROM audit_logs WHERE action LIKE 'DOWNLOAD%'");

        await AssertRejectedAsync(superAdmin, ["car-wash"], "sai-mat-khau", FilePassword, "CURRENT_PASSWORD_WRONG");
        await AssertRejectedAsync(superAdmin, ["car-wash"], AuthTestServices.Password, "ngắn quá", "INVALID_BACKUP_PASSWORD");
        await AssertRejectedAsync(superAdmin, ["car-wash"], AuthTestServices.Password, "hai dòng\nmật khẩu", "INVALID_BACKUP_PASSWORD");
        await AssertRejectedAsync(superAdmin, [], AuthTestServices.Password, FilePassword, "INVALID_BACKUP_MODULES");
        await AssertRejectedAsync(superAdmin, ["car-wash", "cafe"], AuthTestServices.Password, FilePassword, "INVALID_BACKUP_MODULES");
        Assert.Equal(logsBefore, await ScalarAsync("SELECT count(*) FROM audit_logs WHERE action LIKE 'DOWNLOAD%'"));
    }

    // NT27: gửi thẳng yêu cầu tới máy chủ cũng bị từ chối
    [Fact]
    public async Task OtherRolesAreForbidden()
    {
        using var superAdmin = await SignInWithDataAsync();
        var (manager, _) = await _app.SignInNewManagerAsync(superAdmin, await RentalTestApp.CreatePropertyAsync(superAdmin));
        using var managerScope = manager;
        var (owner, _, _) = await _app.SignInNewOwnerAsync();
        using var ownerScope = owner;
        var (cashier, _, cashierName) = await _app.SignInNewOwnerAsync();
        using var cashierScope = cashier;
        await _app.Auth.SetRoleAsync(cashierName, UserRole.Cashier);

        foreach (var client in new[] { manager, owner, cashier })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await SendDownloadAsync(client, ["car-wash"])).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(LastDownloadsPath)).StatusCode);
        }
    }

    // NT27: đang tải vẫn ghi được, và mọi bảng trong file cùng một thời điểm
    [Fact]
    public async Task WritingWhileBackingUpIsNotBlockedAndNotInTheFile()
    {
        using var superAdmin = await SignInWithDataAsync();
        await using var app = CreateApp();
        await using var scope = app.Services.CreateAsyncScope();
        var writer = scope.ServiceProvider.GetRequiredService<IBackupWriter>();
        var encryption = scope.ServiceProvider.GetRequiredService<IFileEncryption>();
        using var file = new MemoryStream();

        await encryption.EncryptAsync(
            async (content, cancellationToken) =>
            {
                // Byte đầu tiên ra sau khi đã đọc tên tiệm, tức là thời điểm của file đã chốt
                await using var pausing = new ActionBeforeFirstWriteStream(
                    content, () => ExecuteAsync("INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at) VALUES ('Thêm lúc đang tải', 99, false, 'CAR_WASH', now(), now())"));
                await writer.WriteAsync([writer.Modules[0]], pausing, cancellationToken);
            },
            FilePassword,
            file,
            TestContext.Current.CancellationToken);

        Assert.Equal(1, await ScalarAsync("SELECT count(*) FROM categories WHERE name = 'Thêm lúc đang tải'"));
        var backup = await BackupFile.OpenAsync(file.ToArray(), FilePassword);
        Assert.DoesNotContain(backup.Rows("car-wash", "\"public\".\"categories\""), row => row.Contains("Thêm lúc đang tải", StringComparison.Ordinal));
    }

    // Lỗi giữa chừng phải thành lỗi tải, không thành file thiếu; và lần sau vẫn tải được
    [Fact]
    public async Task FailureHalfwayBreaksTheDownload()
    {
        using (await SignInWithDataAsync())
        {
            await using var app = CreateApp(services => services.AddScoped<IBackupWriter, FailingWriter>());
            using var superAdmin = new ApiTestClient(app);
            await superAdmin.LoginAsync(await SuperAdminNameAsync());

            await Assert.ThrowsAnyAsync<Exception>(() => SendDownloadAsync(superAdmin, ["car-wash"]));
            var second = await Assert.ThrowsAnyAsync<Exception>(() => SendDownloadAsync(superAdmin, ["car-wash"]));

            // Lỗi của chính việc ghi, không phải "đang có lần tải khác"
            Assert.DoesNotContain("BACKUP_ALREADY_RUNNING", second.ToString(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void OnlyOneDownloadRunsAtATime()
    {
        var slot = new BackupDownloadSlot();

        var first = slot.Acquire();
        Assert.ThrowsAny<Exception>(slot.Acquire);
        first.Dispose();

        slot.Acquire().Dispose();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private WebApplicationFactory<Program> CreateApp(Action<IServiceCollection>? replaceServices = null) =>
        new AppFactory().WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:App", database.AppConnectionString)
            .ConfigureTestServices(services => replaceServices?.Invoke(services)));

    /// <summary>Đăng nhập cấp cao nhất; cơ sở dữ liệu có ít nhất một dòng ở cả hai phần, có ảnh CCCD.</summary>
    private async Task<ApiTestClient> SignInWithDataAsync()
    {
        await ExecuteAsync("""
            INSERT INTO shop_settings (name, created_at, updated_at)
            SELECT 'Tiệm "thử" \ 1', now(), now() WHERE NOT EXISTS (SELECT 1 FROM shop_settings)
            """);
        var superAdmin = await _app.SignInSuperAdminAsync();
        await SalesTestClient.CreateCategoryAsync(superAdmin);
        var propertyId = await RentalTestApp.CreatePropertyAsync(superAdmin);
        var path = $"/api/rental/properties/{propertyId}";
        var tenantId = await RentalTestApp.ReadIdAsync(await superAdmin.SendAsync(
            HttpMethod.Post,
            $"{path}/tenants",
            new { idempotencyKey = Guid.NewGuid().ToString(), fullName = "Võ Minh Khôi", phone = "0901234567", idNumber = "079096001234" }));
        (await superAdmin.SendBytesAsync(HttpMethod.Put, $"{path}/tenants/{tenantId}/documents/FRONT", Jpeg)).EnsureSuccessStatusCode();
        return superAdmin;
    }

    private async Task<string> SuperAdminNameAsync()
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT username FROM users WHERE role = 'SUPER_ADMIN'", connection);
        return (string)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private static async Task<BackupFile> DownloadAsync(ApiTestClient client, string[] modules, string expectedPrefix)
    {
        var response = await SendDownloadAsync(client, modules);
        var body = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches($"^{expectedPrefix}-[0-9]{{4}}-[0-9]{{2}}-[0-9]{{2}}\\.gpg$", response.Content.Headers.ContentDisposition?.FileName);
        return await BackupFile.OpenAsync(body, FilePassword);
    }

    private static Task<HttpResponseMessage> SendDownloadAsync(ApiTestClient client, string[] modules) =>
        client.SendAsync(
            HttpMethod.Post, DownloadPath, new { modules, currentPassword = AuthTestServices.Password, filePassword = FilePassword });

    private static async Task AssertRejectedAsync(
        ApiTestClient client, string[] modules, string currentPassword, string filePassword, string expectedCode)
    {
        var response = await client.SendAsync(HttpMethod.Post, DownloadPath, new { modules, currentPassword, filePassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(expectedCode, await ApiTestClient.ReadErrorCodeAsync(response));
    }

    private static IEnumerable<long> UserIds(BackupFile file, string module) =>
        file.Rows(module, "\"public\".\"users\"").Select(row => long.Parse(row.Split('\t')[0], System.Globalization.CultureInfo.InvariantCulture));

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private sealed class FailingWriter : IBackupWriter
    {
        public IReadOnlyList<BackupModule> Modules { get; } = [new("car-wash", "rua-xe", "DOWNLOAD", "IMPORT", "REJECT_IMPORT")];

        public async Task WriteAsync(IReadOnlyList<BackupModule> modules, Stream destination, CancellationToken cancellationToken)
        {
            await destination.WriteAsync(new byte[1_000_000], cancellationToken);
            throw new InvalidOperationException("Mất kết nối cơ sở dữ liệu");
        }
    }

    /// <summary>Làm một việc ngay trước lần ghi đầu tiên.</summary>
    private sealed class ActionBeforeFirstWriteStream(Stream inner, Func<Task> action) : MemoryStream
    {
        private bool _isDone;

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_isDone)
            {
                _isDone = true;
                await action();
            }

            await inner.WriteAsync(buffer, cancellationToken);
        }
    }
}
