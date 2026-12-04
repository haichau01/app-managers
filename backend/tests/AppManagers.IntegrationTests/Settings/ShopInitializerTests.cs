using AppManagers.Host.Commands;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Security;
using AppManagers.IntegrationTests.Database;
using AppManagers.IntegrationTests.Persistence;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;
using AppManagers.Shared.Settings.Domain;
using CarWash.Api;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Settings;

/// <summary>Lệnh init trên cơ sở dữ liệu mới: thông tin tiệm, chủ tiệm đầu tiên và dữ liệu mục 9.5 (T2, T15).</summary>
public sealed class ShopInitializerTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string OwnerPassword = "mat-khau-chu-tiem";

    private static readonly InitializeShopRequest Request = new("Rửa xe Hải Châu", "chutiem", "Chủ tiệm", OwnerPassword);

    private readonly AppServices _services = new(database, services => services
        .AddAppManagersSecurity()
        .AddCarWashModule()
        .AddScoped<ShopInitializer>()
        .AddSingleton<ICurrentUser>(new AdminCurrentUser()));

    // Một test cho cả lần chạy đầu và lần chạy lại, vì cả hai dùng chung một cơ sở dữ liệu mới
    [Fact]
    public async Task InitializesOnceWithOwnerAndInitialData()
    {
        var ownerId = await InitializeAsync(Request);

        await _services.RunAsync(async services =>
        {
            var dbContext = services.GetRequiredService<AppDbContext>();
            await AssertOwnerAsync(dbContext, ownerId);
            await AssertCatalogAsync(dbContext);
            await AssertCashbookAsync(dbContext);
            await AssertAuditLogsAsync(dbContext, ownerId);
            return true;
        });

        var secondRun = await Assert.ThrowsAsync<BusinessRuleException>(() => InitializeAsync(Request with { OwnerUsername = "chutiem2" }));
        Assert.Equal("ALREADY_INITIALIZED", secondRun.Code);
        Assert.Equal(BusinessRuleKind.Conflict, secondRun.Kind);
    }

    [Theory]
    [InlineData("chu", OwnerPassword, "INVALID_USERNAME")]
    [InlineData("chủ tiệm", OwnerPassword, "INVALID_USERNAME")]
    [InlineData("chutiem", "1234567", "PASSWORD_TOO_SHORT")]
    public async Task RejectsInvalidOwner(string username, string password, string expectedCode)
    {
        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            InitializeAsync(Request with { OwnerUsername = username, OwnerPassword = password }));

        Assert.Equal(expectedCode, exception.Code);
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private Task<long> InitializeAsync(InitializeShopRequest request) =>
        _services.RunAsync(services =>
            services.GetRequiredService<ShopInitializer>().InitializeAsync(request, TestContext.Current.CancellationToken));

    private static async Task AssertOwnerAsync(AppDbContext dbContext, long ownerId)
    {
        var owner = await dbContext.Set<User>().SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(ownerId, owner.Id);
        Assert.Equal("chutiem", owner.Username);
        Assert.Equal(UserRole.Owner, owner.Role);
        Assert.Equal(UserStatus.Active, owner.Status);
        Assert.DoesNotContain(OwnerPassword, owner.PasswordHash, StringComparison.Ordinal);

        var shop = await dbContext.Set<ShopSettings>().SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Rửa xe Hải Châu", shop.Name);
    }

    private static async Task AssertCatalogAsync(AppDbContext dbContext)
    {
        var categoryNames = await dbContext.Set<Category>()
            .OrderBy(category => category.SortOrder)
            .Select(category => category.Name)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["Rửa xe", "Vá vỏ", "Nước hoa", "Phụ tùng", "Nhớt", "Mỡ", "Nước mát", "Dịch vụ khác"], categoryNames);

        var products = await dbContext.Set<Product>().OrderBy(product => product.Code).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(16, products.Count);
        Assert.Equal("SP000001", products[0].Code);
        Assert.Equal("Trọn gói 4", products[0].Name);
        Assert.Equal(80_000, products[0].SalePrice);
        Assert.All(products, product => Assert.False(product.IsStockTracked));

        // Chưa có giá thì Ngừng bán; số lượng lẻ theo lít (mục 9.5)
        var oil = products.Single(product => product.Name == "Nhớt (lít)");
        Assert.Equal(ProductStatus.Discontinued, oil.Status);
        Assert.True(oil.AllowsFractionalQuantity);
        Assert.Equal("nhot (lit)", oil.UnaccentedName);

        var extraWork = products.Single(product => product.Name == "Công việc phát sinh");
        Assert.True(extraWork.RequiresPriceAtSale);
        Assert.Equal(ProductStatus.OnSale, extraWork.Status);
    }

    private static async Task AssertCashbookAsync(AppDbContext dbContext)
    {
        var cashFund = await dbContext.Set<Fund>().SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(FundKind.Cash, cashFund.Kind);
        Assert.Equal(0, cashFund.OpeningBalance);

        var methods = await dbContext.Set<PaymentMethod>().OrderBy(method => method.SortOrder).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["Tiền mặt", "Chuyển khoản"], methods.Select(method => method.Name));
        Assert.Equal(cashFund.Id, methods[0].DefaultFundId);
        Assert.Null(methods[1].DefaultFundId);
    }

    private static async Task AssertAuditLogsAsync(AppDbContext dbContext, long ownerId)
    {
        var ownerLog = await dbContext.Set<AuditLog>()
            .SingleAsync(log => log.Action == "CREATE_USER" && log.EntityId == ownerId, TestContext.Current.CancellationToken);
        Assert.Equal(ActorType.Admin, ownerLog.ActorType);
        Assert.Null(ownerLog.UserId);
        Assert.Contains("\"role\": \"OWNER\"", ownerLog.NewValues, StringComparison.Ordinal);
        Assert.DoesNotContain("password", ownerLog.NewValues, StringComparison.OrdinalIgnoreCase);
    }
}
