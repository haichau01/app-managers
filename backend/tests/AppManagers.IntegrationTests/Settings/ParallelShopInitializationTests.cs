using AppManagers.Host.Commands;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Security;
using AppManagers.IntegrationTests.Database;
using AppManagers.IntegrationTests.Persistence;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Application;
using AppManagers.Shared.Settings.Domain;
using CarWash.Api;
using CarWash.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Settings;

/// <summary>
/// Hai lần init chạy cùng lúc trên cơ sở dữ liệu mới: khoá init cho lần sau chờ rồi thấy dữ liệu của lần trước.
/// Lớp riêng để có cơ sở dữ liệu chưa khởi tạo.
/// </summary>
public sealed class ParallelShopInitializationTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly AppServices _services = new(database, services => services
        .AddAppManagersSecurity()
        .AddCarWashModule()
        .AddScoped<ShopInitializer>()
        .AddSingleton<ICurrentUser>(new AdminCurrentUser()));

    [Fact]
    public async Task OnlyOneOfTwoParallelRunsInitializes()
    {
        var runs = await Task.WhenAll(
            TryInitializeAsync(new InitializeShopRequest("Tiệm A", "chutiema", "Chủ tiệm", "A", "mat-khau-chu-tiem")),
            TryInitializeAsync(new InitializeShopRequest("Tiệm B", "chutiemb", "Chủ tiệm", "B", "mat-khau-chu-tiem")));

        Assert.Single(runs, error => error is null);
        Assert.Single(runs, error => error is { Code: "ALREADY_INITIALIZED" });

        await _services.RunAsync(async services =>
        {
            var dbContext = services.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await dbContext.Set<User>().CountAsync(TestContext.Current.CancellationToken));
            Assert.Equal(1, await dbContext.Set<ShopSettings>().CountAsync(TestContext.Current.CancellationToken));
            Assert.Equal(8, await dbContext.Set<Category>().CountAsync(TestContext.Current.CancellationToken));
            return true;
        });
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    /// <returns>Lỗi nghiệp vụ nếu bị từ chối; null nếu khởi tạo được.</returns>
    private Task<BusinessRuleException?> TryInitializeAsync(InitializeShopRequest request) =>
        _services.RunAsync(async services =>
        {
            try
            {
                await services.GetRequiredService<ShopInitializer>().InitializeAsync(request, TestContext.Current.CancellationToken);
                return null;
            }
            catch (BusinessRuleException exception)
            {
                return exception;
            }
        });
}
