using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppManagers.IntegrationTests.Auth;
using AppManagers.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using static AppManagers.IntegrationTests.Http.SalesTestClient;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Lưu tạm, mở lại, huỷ đơn lưu tạm qua HTTP với PostgreSQL thật (F14, mục 4.3, N32).</summary>
public sealed class DraftOrderEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    // Đủ lần để hai yêu cầu thật sự chạy chồng lên nhau ít nhất một lần nếu thiếu khoá
    private const int ConcurrentRounds = 10;

    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;
    private readonly SalesTestClient _sales;

    public DraftOrderEndpointsTests(MigratedDatabaseFixture database)
    {
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
        _sales = new SalesTestClient(_app, _auth, database.ConnectionString);
    }

    // TC F14: mở lại trên điện thoại khác thấy đủ dòng và đúng giá; 6.2: đúng toàn bộ con số
    [Fact]
    public async Task DraftOfTheSampleOrderIsSavedWithServerTotalsAndOpensOnAnotherPhone()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var (package, oil) = await SampleProductsAsync(owner);
        using var cashier = await _sales.SignInCashierAsync();

        var saved = await SaveDraftAsync(cashier, SampleDraft(Guid.NewGuid().ToString(), package, oil));
        using var otherPhone = await _sales.SignInCashierAsync();
        var reopened = await otherPhone.GetJsonAsync($"{OrdersPath}/{saved.GetProperty("id").GetInt64()}");

        Assert.Equal("DRAFT", reopened.GetProperty("status").GetString());
        Assert.Matches("^DH[0-9]{6}$", reopened.GetProperty("orderCode").GetString());
        Assert.Equal(1, reopened.GetProperty("version").GetInt32());
        Assert.Equal("51A-000.00", reopened.GetProperty("licensePlate").GetString());
        Assert.Equal(1_640_000, reopened.GetProperty("totalListAmount").GetInt64());
        Assert.Equal(1_575_000, reopened.GetProperty("totalLineAmount").GetInt64());
        Assert.Equal(75_000, reopened.GetProperty("orderDiscountAmount").GetInt64());
        Assert.Equal(1_500_000, reopened.GetProperty("amountDue").GetInt64());
        var lines = reopened.GetProperty("lines").EnumerateArray().ToList();
        Assert.Equal([4_286L, 70_714L], lines.Select(line => line.GetProperty("allocatedOrderDiscount").GetInt64()));
        Assert.Equal("5.5", lines[1].GetProperty("quantity").GetString());
        Assert.Equal(280_000, lines[1].GetProperty("unitPrice").GetInt64());
        Assert.True(lines[1].GetProperty("allowsFractionalQuantity").GetBoolean());
        Assert.DoesNotContain("cost", reopened.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    // 4.3: gửi lại Lưu tạm giống hệt thì thành công, không tạo đơn thứ hai, không tăng phiên bản
    [Fact]
    public async Task ResendingTheSameDraftKeepsOneOrderAndVersion()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var (package, oil) = await SampleProductsAsync(owner);
        var draft = SampleDraft(Guid.NewGuid().ToString(), package, oil);

        var first = await SaveDraftAsync(owner, draft);
        var again = await SaveDraftAsync(owner, draft);

        Assert.Equal(first.GetProperty("id").GetInt64(), again.GetProperty("id").GetInt64());
        Assert.Equal(1, again.GetProperty("version").GetInt32());
    }

    // N32: khác nội dung là một lần sửa; đúng phiên bản thì lưu, sai thì từ chối
    [Fact]
    public async Task EditWithStaleVersionIsRejectedButCurrentVersionIsSaved()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var (package, oil) = await SampleProductsAsync(owner);
        var clientOrderId = Guid.NewGuid().ToString();
        await SaveDraftAsync(owner, Draft(clientOrderId, [Line(package, "1", 100_000)]));

        var edited = await SaveDraftAsync(owner, Draft(clientOrderId, [Line(package, "2", 100_000)], version: 1));
        var stale = await owner.SendAsync(HttpMethod.Post, DraftsPath, Draft(clientOrderId, [Line(oil, "1", 280_000)], version: 1));

        Assert.Equal(2, edited.GetProperty("version").GetInt32());
        Assert.Equal(200_000, edited.GetProperty("amountDue").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("ORDER_VERSION_CONFLICT", await ApiTestClient.ReadErrorCodeAsync(stale));
    }

    // 6.1 quy tắc 11, NT10: dòng đã lưu giữ giá lúc thêm; dòng mới với giá cũ bị từ chối để người bán thấy giá mới
    [Fact]
    public async Task SavedLineKeepsItsPriceWhileANewLineMustUseTheNewPrice()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        var package = await CreateProductAsync(owner, categoryId, "Trọn gói 4", 80_000);
        var clientOrderId = Guid.NewGuid().ToString();
        var saved = await SaveDraftAsync(owner, Draft(clientOrderId, [Line(package, "1", 80_000)]));
        var lineId = saved.GetProperty("lines")[0].GetProperty("id").GetInt64();
        await owner.SendAsync(HttpMethod.Put, $"/api/car-wash/products/{package}", new { categoryId, name = "Trọn gói 4", salePrice = 90_000, costPrice = "0" });

        var keepsOldPrice = await SaveDraftAsync(owner, Draft(clientOrderId, [Line(package, "2", 80_000, lineId: lineId)], version: 1));
        var newLineAtOldPrice = await owner.SendAsync(
            HttpMethod.Post,
            DraftsPath,
            Draft(clientOrderId, [Line(package, "2", 80_000, lineId: lineId), Line(package, "1", 80_000)], version: 2));

        Assert.Equal(160_000, keepsOldPrice.GetProperty("amountDue").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, newLineAtOldPrice.StatusCode);
        Assert.Equal("PRICE_CHANGED", await ApiTestClient.ReadErrorCodeAsync(newLineAtOldPrice));
    }

    // TC F07: hàng hoá tắt số lượng lẻ, nhập 1,5 bị báo lỗi
    [Fact]
    public async Task FractionalQuantityOfAWholeOnlyProductIsRejected()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var (package, _) = await SampleProductsAsync(owner);

        var response = await owner.SendAsync(HttpMethod.Post, DraftsPath, Draft(Guid.NewGuid().ToString(), [Line(package, "1.5", 100_000)]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("FRACTIONAL_QUANTITY_NOT_ALLOWED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // NT11: hai dòng Công việc phát sinh 50.000đ và 30.000đ, tổng 80.000đ; giá gợi ý không đổi
    [Fact]
    public async Task ExtraWorkAddedTwiceMakesTwoLinesWithTheirOwnPrices()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        var extraWork = await CreateProductAsync(owner, categoryId, "Công việc phát sinh", 10_000, requiresPriceAtSale: true);

        var saved = await SaveDraftAsync(owner, Draft(
            Guid.NewGuid().ToString(),
            [Line(extraWork, "1", 50_000, note: "Thay bóng đèn"), Line(extraWork, "1", 30_000, note: "Vá vỏ")]));

        Assert.Equal(2, saved.GetProperty("lines").GetArrayLength());
        Assert.Equal(80_000, saved.GetProperty("amountDue").GetInt64());
        Assert.Equal("Thay bóng đèn", saved.GetProperty("lines")[0].GetProperty("note").GetString());
        var product = await owner.GetJsonAsync($"/api/car-wash/products/{extraWork}");
        Assert.Equal(10_000, product.GetProperty("salePrice").GetInt64());
    }

    // 6.1 quy tắc 1, M05: sửa đơn giá của dòng nhập giá khi bán đã lưu tạm thì lưu giá mới, không giữ giá cũ
    [Fact]
    public async Task EditedPriceOfSavedExtraWorkLineIsKept()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        var extraWork = await CreateProductAsync(owner, categoryId, "Công việc phát sinh", 10_000, requiresPriceAtSale: true);
        var clientOrderId = Guid.NewGuid().ToString();
        var saved = await SaveDraftAsync(owner, Draft(clientOrderId, [Line(extraWork, "1", 50_000)]));
        var lineId = saved.GetProperty("lines")[0].GetProperty("id").GetInt64();

        var edited = await SaveDraftAsync(owner, Draft(clientOrderId, [Line(extraWork, "1", 80_000, lineId: lineId)], version: 1));

        Assert.Equal(80_000, edited.GetProperty("lines")[0].GetProperty("unitPrice").GetInt64());
        Assert.Equal(80_000, edited.GetProperty("amountDue").GetInt64());
        Assert.Equal(2, edited.GetProperty("version").GetInt32());
    }

    // 4.3 trường hợp 5: lần lưu đầu đã ghi mà app không nhận phản hồi, sửa rồi lưu lại thì báo xung đột kèm id để tải lại
    [Fact]
    public async Task VersionConflictCarriesTheOrderIdToReload()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var (package, _) = await SampleProductsAsync(owner);
        var clientOrderId = Guid.NewGuid().ToString();
        var orderId = (await SaveDraftAsync(owner, Draft(clientOrderId, [Line(package, "1", 100_000)]))).GetProperty("id").GetInt64();

        var response = await owner.SendAsync(HttpMethod.Post, DraftsPath, Draft(clientOrderId, [Line(package, "2", 100_000)]));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("ORDER_VERSION_CONFLICT", problem.GetProperty("code").GetString());
        Assert.Equal(orderId, problem.GetProperty("orderId").GetInt64());
    }

    // NT03: chỉnh giảm giá trong đơn không đổi giá gốc của hàng hoá
    [Fact]
    public async Task LineDiscountDoesNotChangeTheProduct()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var (package, _) = await SampleProductsAsync(owner);

        var saved = await SaveDraftAsync(owner, Draft(Guid.NewGuid().ToString(), [Line(package, "1", 100_000, "NEW_PRICE", newPrice: 66_667)]));

        Assert.Equal(66_667, saved.GetProperty("lines")[0].GetProperty("discountedPrice").GetInt64());
        Assert.Equal("NEW_PRICE", saved.GetProperty("lines")[0].GetProperty("discountType").GetString());
        var product = await owner.GetJsonAsync($"/api/car-wash/products/{package}");
        Assert.Equal(100_000, product.GetProperty("salePrice").GetInt64());
        Assert.Equal(JsonValueKind.Null, product.GetProperty("discountType").ValueKind);
    }

    // 4.4: huỷ đơn lưu tạm không cần lý do; huỷ lại không lỗi; lưu tạm sau khi huỷ bị từ chối
    [Fact]
    public async Task CancelledDraftCannotBeSavedAgain()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var (package, _) = await SampleProductsAsync(owner);
        using var cashier = await _sales.SignInCashierAsync();
        var clientOrderId = Guid.NewGuid().ToString();
        var orderId = (await SaveDraftAsync(cashier, Draft(clientOrderId, [Line(package, "1", 100_000)]))).GetProperty("id").GetInt64();

        var cancel = await cashier.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-draft", new { });
        var cancelAgain = await cashier.SendAsync(HttpMethod.Post, $"{OrdersPath}/{orderId}/cancel-draft", new { });
        var saveAfterCancel = await cashier.SendAsync(HttpMethod.Post, DraftsPath, Draft(clientOrderId, [Line(package, "2", 100_000)], version: 1));

        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, cancelAgain.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, saveAfterCancel.StatusCode);
        Assert.Equal("ORDER_NOT_DRAFT", await ApiTestClient.ReadErrorCodeAsync(saveAfterCancel));
        var order = await cashier.GetJsonAsync($"{OrdersPath}/{orderId}");
        Assert.Equal("CANCELLED", order.GetProperty("status").GetString());
    }

    // Hai lần gửi Lưu tạm đầu tiên cùng lúc (mạng chậm, bấm hai lần): chỉ một đơn
    [Fact]
    public async Task ParallelFirstSavesOfTheSameOrderCreateOneOrder()
    {
        using var owner = await _sales.SignInOwnerAsync();
        var (package, _) = await SampleProductsAsync(owner);

        for (var round = 0; round < ConcurrentRounds; round++)
        {
            var draft = Draft(Guid.NewGuid().ToString(), [Line(package, "1", 100_000)]);

            var saved = await Task.WhenAll(SaveDraftAsync(owner, draft), SaveDraftAsync(owner, draft));

            Assert.Equal(saved[0].GetProperty("id").GetInt64(), saved[1].GetProperty("id").GetInt64());
        }
    }

    // Thêm dòng đơn cùng lúc xoá hàng hoá: một bên được, bên kia nhận câu báo rõ, không phải lỗi 500 (mục 4 thiết kế source base)
    [Fact]
    public async Task AddingAProductToADraftWhileDeletingItNeverFailsWithAServerError()
    {
        using var first = await _sales.SignInOwnerAsync();
        using var second = await _sales.SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(first);

        for (var round = 0; round < ConcurrentRounds; round++)
        {
            var productId = await CreateProductAsync(first, categoryId, "Chạy đua", 10_000);

            var responses = await Task.WhenAll(
                first.SendAsync(HttpMethod.Post, DraftsPath, Draft(Guid.NewGuid().ToString(), [Line(productId, "1", 10_000)])),
                second.SendAsync(HttpMethod.Delete, $"/api/car-wash/products/{productId}"));

            var statuses = responses.Select(response => response.StatusCode).ToArray();
            Assert.True(
                statuses is [HttpStatusCode.OK, HttpStatusCode.Conflict] or [HttpStatusCode.NotFound, HttpStatusCode.NoContent],
                $"Kết quả lạ: lưu tạm {statuses[0]}, xoá {statuses[1]}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static object SampleDraft(string clientOrderId, long package, long oil) => Draft(
        clientOrderId,
        [Line(package, "1", 100_000, "PERCENT", discountPercent: "10"), Line(oil, "5.5", 280_000, "AMOUNT", discountAmount: 10_000)],
        licensePlate: "51a-000.00",
        orderDiscountType: "AMOUNT",
        orderDiscountAmount: 75_000);

    // Trọn gói 7 100.000đ, Nhớt (lít) 280.000đ có số lượng lẻ (6.2)
    private static async Task<(long Package, long Oil)> SampleProductsAsync(ApiTestClient owner)
    {
        var categoryId = await CreateCategoryAsync(owner);
        var package = await CreateProductAsync(owner, categoryId, "Trọn gói 7", 100_000);
        var oil = await CreateProductAsync(owner, categoryId, "Nhớt (lít)", 280_000, allowsFractionalQuantity: true);
        return (package, oil);
    }
}
