using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Thông tin tiệm qua HTTP (F37, M20): chỉ chủ tiệm sửa được, tên tiệm mở cho M01, có dòng nhật ký.</summary>
public sealed class SettingsEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncLifetime
{
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public SettingsEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    // Bảng chỉ một dòng, các test trong lớp dùng chung: đặt lại về cùng một trạng thái trước mỗi test
    public async ValueTask InitializeAsync()
    {
        await _auth.QueryAsync(async dbContext =>
        {
            var shop = await dbContext.Set<ShopSettings>().SingleOrDefaultAsync(TestContext.Current.CancellationToken);
            if (shop is null)
            {
                dbContext.Add(ShopSettings.Create("Rửa xe thử", _auth.Clock.GetUtcNow()));
            }
            else
            {
                shop.Update("Rửa xe thử", null, null, _auth.Clock.GetUtcNow());
            }

            return await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
    }

    [Fact]
    public async Task ShopNameIsOpenBeforeLoginAndHasOnlyTheName()
    {
        using var client = new ApiTestClient(_app);

        var body = await client.GetJsonAsync("/api/settings/shop-name");

        Assert.Equal("Rửa xe thử", body.GetProperty("name").GetString());
        Assert.Single(body.EnumerateObject());
    }

    [Fact]
    public async Task OwnerUpdatesTheShopAndOnlyChangedFieldsAreLogged()
    {
        var owner = await _auth.CreateUserAsync();
        using var client = new ApiTestClient(_app);
        await client.LoginAsync(owner);

        var update = await client.SendAsync(HttpMethod.Put, "/api/settings/shop", new { name = "Rửa xe thử", address = " 12 Lê Lợi ", phone = "0901 234 567" });
        var shop = await client.GetJsonAsync("/api/settings/shop");

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal("Rửa xe thử", shop.GetProperty("name").GetString());
        Assert.Equal("12 Lê Lợi", shop.GetProperty("address").GetString());
        Assert.Equal("0901 234 567", shop.GetProperty("phone").GetString());

        var log = await LastLogAsync();
        Assert.Equal("UPDATE_SHOP_SETTINGS", log.Action);
        Assert.Equal(ActorType.User, log.ActorType);
        using var oldValues = JsonDocument.Parse(log.OldValues!);
        using var newValues = JsonDocument.Parse(log.NewValues!);
        Assert.Equal(["address", "phone"], oldValues.RootElement.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(JsonValueKind.Null, oldValues.RootElement.GetProperty("address").ValueKind);
        Assert.Equal("12 Lê Lợi", newValues.RootElement.GetProperty("address").GetString());
        Assert.Equal("0901 234 567", newValues.RootElement.GetProperty("phone").GetString());
    }

    [Fact]
    public async Task InvalidPhoneIsABadRequestWithItsCode()
    {
        var owner = await _auth.CreateUserAsync();
        using var client = new ApiTestClient(_app);
        await client.LoginAsync(owner);

        var response = await client.SendAsync(HttpMethod.Put, "/api/settings/shop", new { name = "Rửa xe thử", phone = "090x" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_PHONE", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Bảng 2.2: cài đặt tiệm chỉ chủ tiệm; ẩn mục menu là chưa đủ
    [Fact]
    public async Task CashierCannotReadOrUpdateTheShop()
    {
        var cashier = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(cashier);
        using var client = new ApiTestClient(_app);
        await client.LoginAsync(cashier);

        var read = await client.GetAsync("/api/settings/shop");
        var update = await client.SendAsync(HttpMethod.Put, "/api/settings/shop", new { name = "Tên lạ" });

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal("FORBIDDEN", await ApiTestClient.ReadErrorCodeAsync(read));
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        var name = await _auth.QueryAsync(dbContext => dbContext.Set<ShopSettings>().Select(shop => shop.Name).SingleAsync(TestContext.Current.CancellationToken));
        Assert.Equal("Rửa xe thử", name);
    }

    private Task<AuditLog> LastLogAsync() =>
        _auth.QueryAsync(dbContext => dbContext.Set<AuditLog>().OrderByDescending(log => log.Id).FirstAsync(TestContext.Current.CancellationToken));

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }
}
