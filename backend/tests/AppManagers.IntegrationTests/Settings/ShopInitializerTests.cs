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

    private static readonly InitializeShopRequest Request = new("Rửa xe Hải Châu", "chutiem", "Nguyễn Văn", "Lan", OwnerPassword);

    // 00:30 sáng 05/12 giờ Việt Nam là 17:30 ngày 04/12 theo UTC: quỹ phải bắt đầu ngày 05/12 (mục 16)
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 17, 30, 0, TimeSpan.Zero);

    // Bảng hàng hoá mẫu mục 9.5, chép từ tài liệu. Chưa có giá thì giá 0 và Ngừng bán
    private static readonly ExpectedProduct[] ExpectedProducts =
    [
        new("SP000001", "Rửa xe", "Trọn gói 4", 80_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000002", "Rửa xe", "Trọn gói 4 Taxi", 60_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000003", "Rửa xe", "Trọn gói 5 chỗ", 90_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000004", "Rửa xe", "Trọn gói 7", 100_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000005", "Rửa xe", "Trọn gói 7 Taxi", 70_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000006", "Rửa xe", "Trọn gói 16", 120_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000007", "Rửa xe", "Trọn gói 18 chỗ", 130_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000008", "Rửa xe", "Trọn gói 29-35", 160_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000009", "Rửa xe", "Trọn gói 39", 170_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000010", "Rửa xe", "Trọn gói 45-47", 200_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000011", "Rửa xe", "Rửa ngoài 45-47", 120_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000012", "Rửa xe", "Xe máy", 30_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000013", "Rửa xe", "Xịt gầm", 80_000, "lần", IsFractional: false, RequiresPrice: false, ProductStatus.OnSale),
        new("SP000014", "Nhớt", "Nhớt (lít)", 0, "lít", IsFractional: true, RequiresPrice: false, ProductStatus.Discontinued),
        new("SP000015", "Nước mát", "Nước kính", 0, "lít", IsFractional: true, RequiresPrice: false, ProductStatus.Discontinued),
        new("SP000016", "Dịch vụ khác", "Công việc phát sinh", 10_000, "lần", IsFractional: false, RequiresPrice: true, ProductStatus.OnSale),
    ];

    private readonly AppServices _services = new(database, services => services
        .AddSingleton<TimeProvider>(new FixedTimeProvider(Now))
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

        var products = await dbContext.Set<Product>()
            .Join(dbContext.Set<Category>(), product => product.CategoryId, category => category.Id, (product, category) => new { product, CategoryName = category.Name })
            .OrderBy(row => row.product.Code)
            .ToListAsync(TestContext.Current.CancellationToken);
        var actual = products.Select(row => new ExpectedProduct(
            row.product.Code,
            row.CategoryName,
            row.product.Name,
            row.product.SalePrice,
            row.product.Unit,
            row.product.AllowsFractionalQuantity,
            row.product.RequiresPriceAtSale,
            row.product.Status));
        Assert.Equal(ExpectedProducts, actual);

        // Theo dõi tồn kho tắt đến giai đoạn 3 (T15); tên không dấu để tìm kiếm
        Assert.All(products, row => Assert.False(row.product.IsStockTracked));
        Assert.Equal("nhot (lit)", products.Single(row => row.product.Code == "SP000014").product.UnaccentedName);
    }

    private static async Task AssertCashbookAsync(AppDbContext dbContext)
    {
        var cashFund = await dbContext.Set<Fund>().SingleAsync(fund => fund.Kind == FundKind.Cash, TestContext.Current.CancellationToken);
        var bankAccount = await dbContext.Set<Fund>().SingleAsync(fund => fund.Kind == FundKind.BankAccount, TestContext.Current.CancellationToken);
        Assert.True(bankAccount.IsDefault);
        Assert.Equal(0, cashFund.OpeningBalance);
        Assert.Equal(new DateOnly(2026, 12, 5), cashFund.StartDate);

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
        Assert.Equal(Now, ownerLog.CreatedAt);
        Assert.Contains("\"role\": \"OWNER\"", ownerLog.NewValues, StringComparison.Ordinal);
        Assert.DoesNotContain("password", ownerLog.NewValues, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record ExpectedProduct(
        string Code,
        string CategoryName,
        string Name,
        long SalePrice,
        string? Unit,
        bool IsFractional,
        bool RequiresPrice,
        ProductStatus Status);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
