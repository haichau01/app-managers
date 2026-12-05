using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace AppManagers.IntegrationTests.Http;

/// <summary>
/// Tài khoản nhận tiền (M13, phần form) và hình thức thanh toán (M20) qua HTTP với PostgreSQL thật (F16, F17).
/// Các test trong lớp dùng chung cơ sở dữ liệu, nên mỗi test đặt tên riêng.
/// </summary>
public sealed class CashbookEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string FundsPath = "/api/car-wash/funds";
    private const string PaymentMethodsPath = "/api/car-wash/payment-methods";

    private readonly MigratedDatabaseFixture _database;
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public CashbookEndpointsTests(MigratedDatabaseFixture database)
    {
        _database = database;
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    [Fact]
    public async Task CreatedDefaultAccountIsTheOnlyDefault()
    {
        using var owner = await SignInOwnerAsync();
        var first = await CreateAccountAsync(owner, UniqueName("TK"), isDefault: true);

        var second = await CreateAccountAsync(owner, UniqueName("TK"), isDefault: true);

        var funds = (await owner.GetJsonAsync(FundsPath)).EnumerateArray().ToList();
        Assert.Equal("CASH", funds[0].GetProperty("kind").GetString());
        Assert.False(FundById(funds, first).GetProperty("isDefault").GetBoolean());
        Assert.True(FundById(funds, second).GetProperty("isDefault").GetBoolean());
        Assert.Single(funds, fund => fund.GetProperty("isDefault").GetBoolean());
        Assert.Equal(["CREATE_FUND"], await AuditActionsAsync("funds", second));
    }

    [Fact]
    public async Task SetDefaultMovesTheDefaultAndLogsIt()
    {
        using var owner = await SignInOwnerAsync();
        var first = await CreateAccountAsync(owner, UniqueName("TK"), isDefault: true);
        var second = await CreateAccountAsync(owner, UniqueName("TK"), isDefault: false);

        var response = await owner.SendAsync(HttpMethod.Post, $"{FundsPath}/{second}/set-default");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var funds = (await owner.GetJsonAsync(FundsPath)).EnumerateArray().ToList();
        Assert.False(FundById(funds, first).GetProperty("isDefault").GetBoolean());
        Assert.True(FundById(funds, second).GetProperty("isDefault").GetBoolean());
        Assert.Equal(["CREATE_FUND", "UPDATE_FUND"], await AuditActionsAsync("funds", second));
    }

    [Fact]
    public async Task FundNameTakenIgnoringCaseIsAConflict()
    {
        using var owner = await SignInOwnerAsync();
        var name = UniqueName("Tài khoản");
        await CreateAccountAsync(owner, name, isDefault: false);

        var response = await owner.SendAsync(HttpMethod.Post, FundsPath, new { name = name.ToUpperInvariant() });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("FUND_NAME_TAKEN", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task DefaultAccountCannotBeDeactivated()
    {
        using var owner = await SignInOwnerAsync();
        var account = await CreateAccountAsync(owner, UniqueName("TK"), isDefault: true);

        var response = await owner.SendAsync(HttpMethod.Post, $"{FundsPath}/{account}/deactivate");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("DEFAULT_FUND_CANNOT_BE_DEACTIVATED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task EditedAccountKeepsTheNewDetails()
    {
        using var owner = await SignInOwnerAsync();
        var account = await CreateAccountAsync(owner, UniqueName("TK"), isDefault: false);
        var newName = UniqueName("Sửa");

        var response = await owner.SendAsync(
            HttpMethod.Put,
            $"{FundsPath}/{account}",
            new { name = newName, bankName = "Vietcombank", accountNumber = "0123456789" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var fund = FundById((await owner.GetJsonAsync(FundsPath)).EnumerateArray().ToList(), account);
        Assert.Equal(newName, fund.GetProperty("name").GetString());
        Assert.Equal("Vietcombank", fund.GetProperty("bankName").GetString());
        Assert.Equal("0123456789", fund.GetProperty("accountNumber").GetString());
    }

    // TC F17: tạo "Quẹt thẻ" gắn một tài khoản
    [Fact]
    public async Task CardPaymentMethodBoundToAnAccountIsListedAsActive()
    {
        using var owner = await SignInOwnerAsync();
        var account = await CreateAccountAsync(owner, UniqueName("TK"), isDefault: false);
        var name = UniqueName("Quẹt thẻ");

        var methodId = await CreatePaymentMethodAsync(owner, name, "BANK_TRANSFER", account);

        var method = PaymentMethodById(await owner.GetJsonAsync(PaymentMethodsPath), methodId);
        Assert.Equal(name, method.GetProperty("name").GetString());
        Assert.Equal("BANK_TRANSFER", method.GetProperty("kind").GetString());
        Assert.Equal(account, method.GetProperty("defaultFundId").GetInt64());
        Assert.True(method.GetProperty("isActive").GetBoolean());
        Assert.False(method.GetProperty("hasPayments").GetBoolean());
        Assert.Equal(["CREATE_PAYMENT_METHOD"], await AuditActionsAsync("payment_methods", methodId));
    }

    [Fact]
    public async Task AccountUsedByAPaymentMethodCannotBeDeactivated()
    {
        using var owner = await SignInOwnerAsync();
        var account = await CreateAccountAsync(owner, UniqueName("TK"), isDefault: false);
        await CreatePaymentMethodAsync(owner, UniqueName("Quẹt thẻ"), "BANK_TRANSFER", account);

        var response = await owner.SendAsync(HttpMethod.Post, $"{FundsPath}/{account}/deactivate");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("FUND_USED_BY_PAYMENT_METHOD", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task DeactivatedPaymentMethodCanBeActivatedAgain()
    {
        using var owner = await SignInOwnerAsync();
        var methodId = await CreatePaymentMethodAsync(owner, UniqueName("Ví"), "BANK_TRANSFER", null);

        var deactivate = await owner.SendAsync(HttpMethod.Post, $"{PaymentMethodsPath}/{methodId}/deactivate");
        var afterDeactivate = PaymentMethodById(await owner.GetJsonAsync(PaymentMethodsPath), methodId);
        var activate = await owner.SendAsync(HttpMethod.Post, $"{PaymentMethodsPath}/{methodId}/activate");
        var afterActivate = PaymentMethodById(await owner.GetJsonAsync(PaymentMethodsPath), methodId);

        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);
        Assert.False(afterDeactivate.GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, activate.StatusCode);
        Assert.True(afterActivate.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task UnknownPaymentMethodKindIsRejected()
    {
        using var owner = await SignInOwnerAsync();

        var response = await owner.SendAsync(HttpMethod.Post, PaymentMethodsPath, new { name = UniqueName("Lạ"), kind = "CARD" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task CashierCannotManageFundsOrPaymentMethods()
    {
        var cashierName = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(cashierName);
        using var cashier = new ApiTestClient(_app);
        await cashier.LoginAsync(cashierName);

        var funds = await cashier.GetAsync(FundsPath);
        var createMethod = await cashier.SendAsync(HttpMethod.Post, PaymentMethodsPath, new { name = "Lạ", kind = "CASH" });

        Assert.Equal(HttpStatusCode.Forbidden, funds.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, createMethod.StatusCode);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..30];

    private static JsonElement FundById(List<JsonElement> funds, long fundId) =>
        funds.Single(fund => fund.GetProperty("id").GetInt64() == fundId);

    private static JsonElement PaymentMethodById(JsonElement methods, long paymentMethodId) =>
        methods.EnumerateArray().Single(method => method.GetProperty("id").GetInt64() == paymentMethodId);

    private static async Task<long> CreateAccountAsync(ApiTestClient owner, string name, bool isDefault)
    {
        var response = await owner.SendAsync(HttpMethod.Post, FundsPath, new { name, isDefault });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return created.GetProperty("id").GetInt64();
    }

    private static async Task<long> CreatePaymentMethodAsync(ApiTestClient owner, string name, string kind, long? defaultFundId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, PaymentMethodsPath, new { name, kind, defaultFundId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return created.GetProperty("id").GetInt64();
    }

    private async Task<ApiTestClient> SignInOwnerAsync()
    {
        await EnsureCashFundAsync();
        var client = new ApiTestClient(_app);
        await client.LoginAsync(await _auth.CreateUserAsync());
        return client;
    }

    // Lệnh init nạp quỹ tiền mặt (9.5); cơ sở dữ liệu của test chỉ có migration
    private async Task EnsureCashFundAsync()
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO funds (name, kind, opening_balance, start_date, is_default, is_active, business_line, created_at, updated_at)
            VALUES ('Tiền mặt', 'CASH', 0, current_date, false, true, 'CAR_WASH', now(), now())
            ON CONFLICT DO NOTHING
            """,
            connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<string[]> AuditActionsAsync(string table, long entityId)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT action FROM audit_logs WHERE entity_type = @table AND entity_id = @id ORDER BY id",
            connection);
        command.Parameters.AddWithValue("table", table);
        command.Parameters.AddWithValue("id", entityId);
        var actions = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            actions.Add(reader.GetString(0));
        }

        return [.. actions];
    }
}
