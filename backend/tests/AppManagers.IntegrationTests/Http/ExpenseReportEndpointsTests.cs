using System.Net;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Loại chi và báo cáo khoản chi (F52, F53; M14, M20, M27; 6.1 quy tắc 22; NT32) qua HTTP với PostgreSQL thật.</summary>
public sealed class ExpenseReportEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string ExpenseTypesPath = "/api/car-wash/expense-types";
    private const string FundEntriesPath = "/api/car-wash/fund-entries";
    private const string CategoriesPath = "/api/car-wash/categories";

    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public ExpenseReportEndpointsTests(MigratedDatabaseFixture database)
    {
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, new AuthTestServices(database), database.ConnectionString);
    }

    private static string Period
    {
        get
        {
            var today = VietnamClock.DateOf(DateTimeOffset.UtcNow);
            return $"from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}";
        }
    }

    // NT32: mỗi test khác trong lớp không ghi phiếu, nên tổng của kỳ là đúng các phiếu ở đây
    [Fact]
    public async Task ReportGroupsExpensesByTypeAndPurchasedCategoryAndMatchesTheCashbook()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var electricityId = await CreateTypeAsync(owner, "Điện test");

        await PayAsync(owner, setup, 1_200_000, electricityId, "Kỳ tháng 12");
        await PayAsync(owner, setup, 300_000, electricityId, null);
        await PayAsync(owner, setup, 50_000, null, "Phiếu của bản app cũ");
        await CancelAsync(owner, await PayAsync(owner, setup, 99_000, electricityId, "Ghi nhầm"));
        await OkAsync(owner, FundEntriesPath, new { idempotencyKey = NewKey(), kind = "FUND_TRANSFER", amount = 400_000, fundId = setup.CashFundId, toFundId = setup.AccountId });

        // Hoàn tiền khi huỷ hoá đơn là tiền ra nhưng không phải khoản chi
        var invoice = await CheckoutAsync(owner, Checkout(SampleOrder(NewKey(), setup), 1_500_000, [Cash(setup, 1_500_000)]));
        await owner.SendAsync(HttpMethod.Post, $"{OrdersPath}/{invoice.GetProperty("id").GetInt64()}/cancel-invoice", new { reason = "Khách đổi ý" });

        // Hàng ở danh mục con tính vào danh mục cha; phiếu nhập không trả từ quỹ thì chưa có tiền ra
        var parentName = $"Nhớt {Guid.NewGuid():N}"[..20];
        var parentId = await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, CategoriesPath, new { name = parentName }));
        await owner.SendAsync(HttpMethod.Put, $"{CategoriesPath}/{setup.CategoryId}/parent", new { parentId });
        await owner.SendAsync(HttpMethod.Post, $"/api/car-wash/products/{setup.OilId}/start-stock-tracking");
        await PurchaseAsync(owner, setup.OilId, setup.CashFundId);
        await PurchaseAsync(owner, setup.OilId, fundId: null);

        var report = await owner.GetJsonAsync($"/api/car-wash/reports/expenses?{Period}");
        var document = await owner.GetJsonAsync($"/api/car-wash/exports/expenses?{Period}&format=JSON");
        var balances = await owner.GetJsonAsync($"/api/car-wash/funds/balances?{Period}");

        // 5,5 lít x 215.001đ = 1.182.505,5 làm tròn 1.182.506, đúng số của phiếu chi
        Assert.Equal(
            [("Điện test", 1_500_000L, 2), ($"Nhập hàng: {parentName}", 1_182_506L, 1), ("Chưa phân loại", 50_000L, 1)],
            report.GetProperty("rows").EnumerateArray().Select(row =>
                (row.GetProperty("name").GetString()!, row.GetProperty("amount").GetInt64(), row.GetProperty("entries").GetArrayLength())));
        var total = report.GetProperty("totalAmount").GetInt64();
        Assert.Equal(2_732_506, total);
        Assert.Equal(balances.GetProperty("total").GetProperty("totalOut").GetInt64(), total + 1_500_000);

        var sections = document.GetProperty("sections").EnumerateArray().ToList();
        Assert.Equal(["Theo loại", "Chi tiết phiếu"], sections.Select(section => section.GetProperty("name").GetString()));
        Assert.All(sections, section => Assert.Contains(
            section.GetProperty("tables")[0].GetProperty("totalRow").EnumerateArray(),
            cell => cell.ValueKind == JsonValueKind.Number && cell.GetInt64() == total));
        Assert.Equal(4, sections[1].GetProperty("tables")[0].GetProperty("rows").GetArrayLength());

        var excel = await owner.GetAsync($"/api/car-wash/exports/expenses?{Period}");
        Assert.Equal(HttpStatusCode.OK, excel.StatusCode);
        Assert.StartsWith("KhoanChi_", excel.Content.Headers.ContentDisposition?.FileName?.Trim('"'), StringComparison.Ordinal);

        // M12: ghi chú kèm tên loại chi ở trước
        var entries = await owner.GetJsonAsync($"{FundEntriesPath}?scope=CASH&{Period}&kind=OTHER_OUT");
        Assert.Contains(entries.GetProperty("items").EnumerateArray(), item => item.GetProperty("description").GetString() == "Điện test: Kỳ tháng 12");
    }

    // F52: danh sách ban đầu tự có; tên không trùng; ngừng dùng thì không ghi phiếu mới được
    [Fact]
    public async Task ExpenseTypesCanBeAddedRenamedAndDeactivated()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var setup = await _sales.SetupAsync(owner);
        var typeId = await CreateTypeAsync(owner, $"Loại {Guid.NewGuid():N}"[..20]);
        var newName = $"Khăn lau {Guid.NewGuid():N}"[..20];

        var renamed = await owner.SendAsync(HttpMethod.Put, $"{ExpenseTypesPath}/{typeId}", new { name = newName });
        var duplicate = await owner.SendAsync(HttpMethod.Post, ExpenseTypesPath, new { name = newName.ToUpperInvariant() });
        var deactivated = await owner.SendAsync(HttpMethod.Post, $"{ExpenseTypesPath}/{typeId}/deactivate");
        var payment = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, Payment(setup, 10_000, typeId, null));
        var unknown = await owner.SendAsync(HttpMethod.Post, FundEntriesPath, Payment(setup, 10_000, long.MaxValue, null));

        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        Assert.Equal("EXPENSE_TYPE_NAME_TAKEN", await ApiTestClient.ReadErrorCodeAsync(duplicate));
        Assert.Equal(HttpStatusCode.NoContent, deactivated.StatusCode);
        Assert.Equal("EXPENSE_TYPE_INACTIVE", await ApiTestClient.ReadErrorCodeAsync(payment));
        Assert.Equal("EXPENSE_TYPE_NOT_FOUND", await ApiTestClient.ReadErrorCodeAsync(unknown));
        var type = (await owner.GetJsonAsync(ExpenseTypesPath)).EnumerateArray().Single(item => item.GetProperty("id").GetInt64() == typeId);
        Assert.Equal(newName, type.GetProperty("name").GetString());
        Assert.False(type.GetProperty("isActive").GetBoolean());
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    private static string NewKey() => Guid.NewGuid().ToString();

    private static object Payment(Setup setup, long amount, long? expenseTypeId, string? description) =>
        new { idempotencyKey = NewKey(), kind = "OTHER_OUT", amount, fundId = setup.CashFundId, expenseTypeId, description };

    // Gọi danh sách trước như app: lần đầu tạo bộ loại chi ban đầu
    private static async Task<long> CreateTypeAsync(ApiTestClient owner, string name)
    {
        var defaults = await owner.GetJsonAsync(ExpenseTypesPath);
        Assert.Contains(defaults.EnumerateArray(), type => type.GetProperty("name").GetString() == "Tiền điện");
        return await ReadIdAsync(await owner.SendAsync(HttpMethod.Post, ExpenseTypesPath, new { name }));
    }

    private static async Task<long> PayAsync(ApiTestClient owner, Setup setup, long amount, long? expenseTypeId, string? description) =>
        await OkAsync(owner, FundEntriesPath, Payment(setup, amount, expenseTypeId, description));

    private static async Task CancelAsync(ApiTestClient owner, long fundEntryId)
    {
        var response = await owner.SendAsync(HttpMethod.Post, $"{FundEntriesPath}/{fundEntryId}/cancel", new { reason = "Ghi nhầm" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static Task<long> PurchaseAsync(ApiTestClient owner, long productId, long? fundId) =>
        OkAsync(owner, "/api/car-wash/stock-documents", new
        {
            idempotencyKey = NewKey(),
            kind = "PURCHASE",
            fundId,
            lines = new[] { new { productId, quantity = "5.5", unitPrice = 215_001 } },
        });

    private static async Task<long> OkAsync(ApiTestClient owner, string path, object body)
    {
        var response = await owner.SendAsync(HttpMethod.Post, path, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await ReadIdAsync(response);
    }
}
