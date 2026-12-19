using System.Net;
using AppManagers.Host;
using AppManagers.Host.Commands;
using AppManagers.Infrastructure.Persistence;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.IntegrationTests.Http;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;
using AppManagers.Shared.Settings.Domain;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Inventory;
using CarWash.Domain.Sales;
using CarWash.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rental.Infrastructure;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Settings;

/// <summary>
/// Lệnh reset-test-data (mục 4.7 bước 5) với PostgreSQL thật: bán thử, nhập kho thử, nhập số dư thử qua API,
/// rồi xoá bằng tài khoản chủ như lệnh chạy trên máy chủ.
/// </summary>
public sealed class TestDataResetTests : IClassFixture<MigratedDatabaseFixture>, IAsyncLifetime
{
    private const long ManualCostOfUntrackedProduct = 30_000;

    private readonly MigratedDatabaseFixture _database;
    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;
    private readonly ServiceProvider _adminServices;

    public TestDataResetTests(MigratedDatabaseFixture database)
    {
        _database = database;
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
        // Như Program.cs với lệnh reset-test-data: tài khoản chủ, người làm là ADMIN
        _adminServices = new ServiceCollection()
            .AddLogging()
            .AddAppManagersPersistence(database.ConnectionString)
            .AddCarWashInfrastructure()
            .AddRentalInfrastructure()
            .AddSharedUseCases()
            .AddSingleton<ICurrentUser>(new AdminCurrentUser())
            .BuildServiceProvider();
    }

    public async ValueTask InitializeAsync()
    {
        await using var context = _database.CreateContext();
        if (!await context.Set<ShopSettings>().AnyAsync(TestContext.Current.CancellationToken))
        {
            context.Add(ShopSettings.Create("Tiệm thử", DateTimeOffset.UtcNow));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task RefusesWhileSomeoneIsSignedInAndKeepsEverything()
    {
        var owner = await _sales.SignInOwnerAsync();
        try
        {
            var setup = await _sales.SetupAsync(owner);
            await SellSampleOrderAsync(owner, setup);
            var ordersBefore = await CountAsync<Order>();

            var error = await Assert.ThrowsAsync<BusinessRuleException>(ResetAsync);

            Assert.Equal(TestDataReset.OpenSessionsExistCode, error.Code);
            Assert.Equal(ordersBefore, await CountAsync<Order>());
        }
        finally
        {
            // Lớp này dùng chung cơ sở dữ liệu: đăng xuất để test xoá không bị phiên này chặn
            await LogOutAsync(owner);
        }
    }

    [Fact]
    public async Task ErasesTestDataKeepsCatalogAndRestartsCodes()
    {
        var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await StartTrackingAsync(owner, setup.OilId);
        await BuyOilAsync(owner, setup);
        await SellSampleOrderAsync(owner, setup);
        await SetOpeningBalanceAsync(owner, setup.AccountId);
        await SetManualCostAsync(setup.PackageId);
        await LogOutAsync(owner);
        var preview = await PreviewAsync();
        var today = VietnamClock.DateOf(DateTimeOffset.UtcNow);

        var erasedRows = await ResetAsync();

        Assert.Equal("Tiệm thử", preview.ShopName);
        Assert.Equal(preview.RowsToErase, erasedRows);
        Assert.True(erasedRows["\"public\".\"orders\""] > 0);
        Assert.True(erasedRows["\"public\".\"stock_movements\""] > 0);
        Assert.Equal(0, await CountAsync<Order>());
        Assert.Equal(0, await CountAsync<Payment>());
        Assert.Equal(0, await CountAsync<FundEntry>());
        Assert.Equal(0, await CountAsync<StockDocument>());
        Assert.Equal(0, await CountAsync<StockMovement>());

        await using var context = _database.CreateContext();
        var oil = await context.Set<Product>().SingleAsync(product => product.Id == setup.OilId, TestContext.Current.CancellationToken);
        var package = await context.Set<Product>().SingleAsync(product => product.Id == setup.PackageId, TestContext.Current.CancellationToken);
        var account = await context.Set<Fund>().SingleAsync(fund => fund.Id == setup.AccountId, TestContext.Current.CancellationToken);
        Assert.Equal((0m, 0m), (oil.StockQuantity, oil.CostPrice));
        Assert.True(oil.IsStockTracked);
        Assert.Equal(ManualCostOfUntrackedProduct, package.CostPrice);
        Assert.Equal(0L, account.OpeningBalance);
        Assert.InRange(account.StartDate, today, today.AddDays(1));
        Assert.True(await context.Set<AuditLog>().AnyAsync(log => log.Action == TestDataReset.ResetTestDataAction, TestContext.Current.CancellationToken));
        var restartedPrefixes = await ListCodePrefixesAsync();
        Assert.NotEmpty(restartedPrefixes);
        var countersNotRestarted = await context.Set<Counter>()
            .Where(counter => restartedPrefixes.Contains(counter.Prefix) && counter.LastValue != 0)
            .Select(counter => counter.Prefix)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Empty(countersNotRestarted);

        // Bán thật đầu tiên nhận lại mã số 1
        using var ownerAgain = await _sales.SignInOwnerAsync();
        var firstRealInvoice = await SellSampleOrderAsync(ownerAgain, setup);
        Assert.Equal("HD000001", firstRealInvoice);

        // Cơ sở dữ liệu dùng chung cả lớp: còn phiên này thì test chạy sau bị từ chối
        await LogOutAsync(ownerAgain);
    }

    // L1: hai bảng funds, fund_entries trùng tên khác schema. Module này xoá dữ liệu thử thì module kia còn nguyên
    [Theory]
    [InlineData("rental", "rental")]
    [InlineData("car-wash", "public")]
    public async Task ErasingOneModuleKeepsTheOther(string moduleName, string erasedSchema)
    {
        var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        await SetOpeningBalanceAsync(owner, setup.AccountId);
        await SellSampleOrderAsync(owner, setup);
        await LogOutAsync(owner);
        await using var rentalApp = new RentalTestApp(_database);
        using var superAdmin = await rentalApp.SignInSuperAdminAsync();
        var propertyId = await RentalTestApp.CreatePropertyAsync(superAdmin);
        await RecordRentalReceiptAsync(superAdmin, propertyId);
        var leasedRoomPath = await LeaseRoomAsync(superAdmin, propertyId);
        var before = await CashbookTotalsAsync();
        Assert.All(before.Values, totals => Assert.True(totals.EntryCount > 0 && totals.OpeningTotal > 0));

        await superAdmin.SendAsync(HttpMethod.Post, "/api/auth/logout", new { });
        await ResetAsync(moduleName);

        var after = await CashbookTotalsAsync();
        var keptSchema = before.Keys.Single(schema => schema != erasedSchema);
        Assert.Equal((0L, 0L), after[erasedSchema]);
        Assert.Equal(before[keptSchema], after[keptSchema]);

        // Xoá hợp đồng thử thì phòng phải cho thuê lại được
        using var superAdminAgain = await rentalApp.SignInSuperAdminAsync();
        Assert.Equal(
            erasedSchema == "rental" ? "VACANT" : "OCCUPIED",
            (await superAdminAgain.GetJsonAsync(leasedRoomPath)).GetProperty("status").GetString());
        await superAdminAgain.SendAsync(HttpMethod.Post, "/api/auth/logout", new { });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("khac")]
    public async Task ModuleMustBeNamed(string? moduleName)
    {
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => ResetAsync(moduleName));

        Assert.Equal(TestDataReset.UnknownModuleCode, error.Code);
    }

    public async ValueTask DisposeAsync()
    {
        await _adminServices.DisposeAsync();
        await _app.DisposeAsync();
    }

    private async Task<TestDataResetPreview> PreviewAsync()
    {
        await using var scope = _adminServices.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TestDataReset>().PreviewAsync("car-wash", TestContext.Current.CancellationToken);
    }

    private Task<IReadOnlyDictionary<string, long>> ResetAsync() => ResetAsync("car-wash");

    private async Task<IReadOnlyDictionary<string, long>> ResetAsync(string? moduleName)
    {
        await using var scope = _adminServices.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TestDataReset>().ResetAsync(moduleName, TestContext.Current.CancellationToken);
    }

    private async Task<List<string>> ListCodePrefixesAsync()
    {
        await using var scope = _adminServices.CreateAsyncScope();
        var prefixes = new List<string>();
        foreach (var eraser in scope.ServiceProvider.GetServices<ITestDataEraser>().Where(eraser => eraser.ModuleName == "car-wash"))
        {
            prefixes.AddRange(await eraser.ListCodePrefixesAsync(TestContext.Current.CancellationToken));
        }

        return prefixes;
    }

    private async Task<int> CountAsync<TEntity>()
        where TEntity : class
    {
        await using var context = _database.CreateContext();
        return await context.Set<TEntity>().CountAsync(TestContext.Current.CancellationToken);
    }

    private static async Task RecordRentalReceiptAsync(ApiTestClient superAdmin, long propertyId)
    {
        var path = $"/api/rental/properties/{propertyId}";
        var fundId = (await superAdmin.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64();
        (await superAdmin.SendAsync(HttpMethod.Put, $"{path}/funds/{fundId}", new { openingBalance = 1_000_000 })).EnsureSuccessStatusCode();
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/fund-entries", new
        {
            idempotencyKey = Guid.NewGuid().ToString(), kind = "OTHER_IN", amount = 50_000, fundId, description = "Thu thử",
        })).EnsureSuccessStatusCode();
    }

    private static async Task<string> LeaseRoomAsync(ApiTestClient superAdmin, long propertyId)
    {
        var path = $"/api/rental/properties/{propertyId}";
        var roomId = await RentalTestApp.ReadIdAsync(await RentalTestApp.CreateRoomAsync(superAdmin, propertyId, "101"));
        var mainTenantId = await RentalTestApp.ReadIdAsync(
            await superAdmin.SendAsync(HttpMethod.Post, $"{path}/tenants", new { idempotencyKey = Guid.NewGuid().ToString(), fullName = "Khách thử" }));
        var leaseId = await RentalTestApp.ReadIdAsync(await superAdmin.SendAsync(HttpMethod.Post, $"{path}/rooms/{roomId}/leases", new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            mainTenantId,
            startDate = "2026-12-01",
            rent = 2_000_000,
            depositAmount = 0,
            occupantCount = 1,
            vehicleCount = 0,
            electricityReading = "0",
            waterReading = "0",
        }));
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/bills", new
        {
            period = "2026-12",
            readings = new[] { new { leaseId, electricity = new { reading = "1" }, water = new { reading = "1" } } },
        })).EnsureSuccessStatusCode();
        (await superAdmin.SendAsync(HttpMethod.Post, $"{path}/leases/{leaseId}/rent-receipts", new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            amount = 1_000,
            fundId = (await superAdmin.GetJsonAsync($"{path}/funds"))[0].GetProperty("id").GetInt64(),
        })).EnsureSuccessStatusCode();
        return $"{path}/rooms/{roomId}";
    }

    private async Task<Dictionary<string, (long EntryCount, long OpeningTotal)>> CashbookTotalsAsync()
    {
        await using var context = _database.CreateContext();
        return new()
        {
            ["public"] = (
                await context.Set<FundEntry>().LongCountAsync(TestContext.Current.CancellationToken),
                await context.Set<Fund>().SumAsync(fund => fund.OpeningBalance, TestContext.Current.CancellationToken)),
            ["rental"] = (
                await context.Set<Rental.Domain.Cashbook.FundEntry>().LongCountAsync(TestContext.Current.CancellationToken),
                await context.Set<Rental.Domain.Cashbook.Fund>().SumAsync(fund => fund.OpeningBalance, TestContext.Current.CancellationToken)),
        };
    }

    private async Task SetManualCostAsync(long productId)
    {
        await using var context = _database.CreateContext();
        await context.Database.ExecuteSqlAsync(
            $"UPDATE products SET cost_price = {ManualCostOfUntrackedProduct} WHERE id = {productId}",
            TestContext.Current.CancellationToken);
    }

    private static async Task<string> SellSampleOrderAsync(ApiTestClient owner, Setup setup) =>
        (await CheckoutAsync(owner, Checkout(SampleOrder(Guid.NewGuid().ToString(), setup), 1_500_000, [Cash(setup, 1_500_000)])))
            .GetProperty("invoiceCode").GetString()!;

    private static async Task StartTrackingAsync(ApiTestClient owner, long productId) =>
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await owner.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{productId}/start-stock-tracking")).StatusCode);

    private static async Task BuyOilAsync(ApiTestClient owner, Setup setup)
    {
        var response = await owner.SendAsync(HttpMethod.Post, "/api/car-wash/stock-documents", new
        {
            idempotencyKey = Guid.NewGuid().ToString(),
            kind = "PURCHASE",
            supplierName = "Cửa hàng nhớt",
            fundId = setup.AccountId,
            lines = new[] { new { productId = setup.OilId, quantity = "10", unitPrice = 200_000 } },
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task SetOpeningBalanceAsync(ApiTestClient owner, long fundId)
    {
        var today = VietnamClock.DateOf(DateTimeOffset.UtcNow).AddDays(-3).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var response = await owner.SendAsync(HttpMethod.Put, $"/api/car-wash/funds/{fundId}/opening", new { openingBalance = 5_000_000, startDate = today });
        Assert.True(response.IsSuccessStatusCode);
    }

    private static async Task LogOutAsync(ApiTestClient owner)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await owner.SendAsync(HttpMethod.Post, "/api/auth/logout", new { })).StatusCode);
        owner.Dispose();
    }
}
