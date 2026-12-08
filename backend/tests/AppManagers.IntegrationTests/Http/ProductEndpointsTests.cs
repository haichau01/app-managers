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
/// Hàng hoá qua HTTP với PostgreSQL thật (M11; F05–F08). Các test trong lớp dùng chung cơ sở dữ liệu,
/// nên mỗi test tạo danh mục riêng.
/// </summary>
public sealed class ProductEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string ProductsPath = "/api/car-wash/products";
    private const string CategoriesPath = "/api/car-wash/categories";

    // Đủ lần để hai yêu cầu thật sự chạy chồng lên nhau ít nhất một lần nếu thiếu khoá
    private const int ConcurrentRounds = 10;

    private readonly MigratedDatabaseFixture _database;
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public ProductEndpointsTests(MigratedDatabaseFixture database)
    {
        _database = database;
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    // NT01 (phần hàng hoá): tên, giá, giảm giá; 6.2: 100.000đ giảm 10% còn 90.000đ
    [Fact]
    public async Task CreatedProductIsListedWithCodeAndDiscountedPrice()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);

        var created = await CreateAsync(owner, Body(categoryId, "Trọn gói 7", 100_000, discountType: "PERCENT", discountPercent: "10"));

        var product = await owner.GetJsonAsync($"{ProductsPath}/{created.Id}");
        Assert.Matches("^SP[0-9]{6}$", created.Code);
        Assert.Equal(created.Code, product.GetProperty("code").GetString());
        Assert.Equal("tron goi 7", product.GetProperty("unaccentedName").GetString());
        Assert.Equal(100_000, product.GetProperty("salePrice").GetInt64());
        Assert.Equal("PERCENT", product.GetProperty("discountType").GetString());
        Assert.Equal("10", product.GetProperty("discountPercent").GetString());
        Assert.Equal(90_000, product.GetProperty("discountedPrice").GetInt64());
        Assert.Equal("ON_SALE", product.GetProperty("status").GetString());
        Assert.False(product.GetProperty("hasSales").GetBoolean());
        Assert.Contains((await owner.GetJsonAsync(ProductsPath)).EnumerateArray(), item => item.GetProperty("id").GetInt64() == created.Id);
        Assert.Equal(["CREATE_PRODUCT"], await AuditActionsAsync(created.Id));
    }

    // F06: mã tự sinh, không trùng, liên tục
    [Fact]
    public async Task CodesFollowEachOther()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);

        var first = await CreateAsync(owner, Body(categoryId, "Xịt gầm", 80_000));
        var second = await CreateAsync(owner, Body(categoryId, "Rửa ngoài", 120_000));

        Assert.Equal(CodeNumber(first.Code) + 1, CodeNumber(second.Code));
    }

    // 5.2: trùng tên trong danh mục chỉ cảnh báo, vẫn lưu được
    [Fact]
    public async Task SameNameInTheSameCategoryIsSaved()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        await CreateAsync(owner, Body(categoryId, "Xe máy", 30_000));

        var response = await owner.SendAsync(HttpMethod.Post, ProductsPath, Body(categoryId, "Xe máy", 30_000));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // F07: cho phép số lượng lẻ; giá vốn đi dạng chuỗi (K5)
    [Fact]
    public async Task UpdateSavesEveryFieldAndLogsOnlyChangedOnes()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        var otherCategoryId = await CreateCategoryAsync(owner);
        var created = await CreateAsync(owner, Body(categoryId, "Nhớt", 280_000));

        var response = await owner.SendAsync(
            HttpMethod.Put,
            $"{ProductsPath}/{created.Id}",
            Body(otherCategoryId, "Nhớt", 290_000, discountType: "AMOUNT", discountAmount: 10_000, unit: "lít", allowsFractionalQuantity: true, costPrice: "185000.5"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var product = await owner.GetJsonAsync($"{ProductsPath}/{created.Id}");
        Assert.Equal(otherCategoryId, product.GetProperty("categoryId").GetInt64());
        Assert.Equal(280_000, product.GetProperty("discountedPrice").GetInt64());
        Assert.Equal("lít", product.GetProperty("unit").GetString());
        Assert.True(product.GetProperty("allowsFractionalQuantity").GetBoolean());
        Assert.Equal("185000.5", product.GetProperty("costPrice").GetString());
        Assert.Equal(["CREATE_PRODUCT", "UPDATE_PRODUCT"], await AuditActionsAsync(created.Id));
        Assert.DoesNotContain("name", await LoggedChangedFieldsAsync(created.Id));
    }

    // F08, T34: nhập giá khi bán thì không giữ giảm giá mặc định
    [Fact]
    public async Task PriceAtSaleProductKeepsNoDiscount()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);

        var created = await CreateAsync(
            owner,
            Body(categoryId, "Công việc phát sinh", 10_000, discountType: "PERCENT", discountPercent: "10", requiresPriceAtSale: true));

        var product = await owner.GetJsonAsync($"{ProductsPath}/{created.Id}");
        Assert.True(product.GetProperty("requiresPriceAtSale").GetBoolean());
        Assert.Equal(JsonValueKind.Null, product.GetProperty("discountType").ValueKind);
        Assert.Equal(10_000, product.GetProperty("discountedPrice").GetInt64());
    }

    [Fact]
    public async Task AmountDiscountAbovePriceIsRejected()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);

        var response = await owner.SendAsync(HttpMethod.Post, ProductsPath, Body(categoryId, "Vá vỏ", 50_000, discountType: "AMOUNT", discountAmount: 50_001));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_DISCOUNT", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Thiếu giá bán thì không được thành hàng hoá 0đ
    [Fact]
    public async Task MissingSalePriceIsAValidationError()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);

        var response = await owner.SendAsync(HttpMethod.Post, ProductsPath, new { categoryId, name = "Không giá", status = "ON_SALE" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // K5: số lẻ gửi dạng số thì JavaScript có thể đã làm sai; chỉ nhận chuỗi
    [Fact]
    public async Task PercentSentAsANumberIsRejected()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);

        var response = await owner.SendAsync(
            HttpMethod.Post,
            ProductsPath,
            new { categoryId, name = "Số thực", salePrice = 10_000, discountType = "PERCENT", discountPercent = 10.5m, status = "ON_SALE" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MissingCategoryIsNotFound()
    {
        using var owner = await SignInOwnerAsync();

        var response = await owner.SendAsync(HttpMethod.Post, ProductsPath, Body(999_999, "Lạc", 10_000));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CATEGORY_NOT_FOUND", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task DiscontinueAndResumeAreSavedAndLogged()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        var created = await CreateAsync(owner, Body(categoryId, "Nước kính", 50_000));

        var discontinue = await owner.SendAsync(HttpMethod.Post, $"{ProductsPath}/{created.Id}/discontinue");
        var statusAfterDiscontinue = (await owner.GetJsonAsync($"{ProductsPath}/{created.Id}")).GetProperty("status").GetString();
        var resume = await owner.SendAsync(HttpMethod.Post, $"{ProductsPath}/{created.Id}/resume");
        var resumeAgain = await owner.SendAsync(HttpMethod.Post, $"{ProductsPath}/{created.Id}/resume");

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.NoContent, HttpStatusCode.NoContent], new[] { discontinue.StatusCode, resume.StatusCode, resumeAgain.StatusCode });
        Assert.Equal("DISCONTINUED", statusAfterDiscontinue);
        Assert.Equal("ON_SALE", (await owner.GetJsonAsync($"{ProductsPath}/{created.Id}")).GetProperty("status").GetString());
        Assert.Equal(["CREATE_PRODUCT", "UPDATE_PRODUCT", "UPDATE_PRODUCT"], await AuditActionsAsync(created.Id));
    }

    [Fact]
    public async Task ProductNeverSoldIsDeleted()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        var created = await CreateAsync(owner, Body(categoryId, "Tạm", 10_000));

        var response = await owner.SendAsync(HttpMethod.Delete, $"{ProductsPath}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"{ProductsPath}/{created.Id}")).StatusCode);
        Assert.Contains("DELETE_PRODUCT", await AuditActionsAsync(created.Id));
    }

    // F06: đã có trong đơn thì chỉ ngừng bán
    [Fact]
    public async Task ProductInAnOrderIsNotDeleted()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        var created = await CreateAsync(owner, Body(categoryId, "Đã bán", 10_000));
        await InsertOrderLineAsync(created.Id, categoryId);

        var response = await owner.SendAsync(HttpMethod.Delete, $"{ProductsPath}/{created.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("PRODUCT_HAS_SALES", await ApiTestClient.ReadErrorCodeAsync(response));
        Assert.True((await owner.GetJsonAsync($"{ProductsPath}/{created.Id}")).GetProperty("hasSales").GetBoolean());
        var listed = (await owner.GetJsonAsync(ProductsPath)).EnumerateArray()
            .Single(item => item.GetProperty("id").GetInt64() == created.Id);
        Assert.True(listed.GetProperty("hasSales").GetBoolean());
    }

    // Bảng 2.2: hàng hoá có giá vốn, chỉ chủ tiệm; gọi thẳng API cũng bị chặn
    [Fact]
    public async Task CashierCannotListOrCreateProducts()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateCategoryAsync(owner);
        var cashierName = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(cashierName);
        using var cashier = new ApiTestClient(_app);
        await cashier.LoginAsync(cashierName);

        var list = await cashier.GetAsync(ProductsPath);
        var create = await cashier.SendAsync(HttpMethod.Post, ProductsPath, Body(categoryId, "Lạ", 10_000));

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    // Thêm hàng hoá cùng lúc xoá danh mục: một bên được, bên kia nhận câu báo rõ, không phải lỗi 500 của khoá ngoại
    [Fact]
    public async Task AddingAProductWhileDeletingItsCategoryNeverFailsWithAServerError()
    {
        using var first = await SignInOwnerAsync();
        using var second = await SignInOwnerAsync();

        for (var round = 0; round < ConcurrentRounds; round++)
        {
            var categoryId = await CreateCategoryAsync(first);

            var responses = await Task.WhenAll(
                first.SendAsync(HttpMethod.Post, ProductsPath, Body(categoryId, "Chạy đua", 10_000)),
                second.SendAsync(HttpMethod.Delete, $"{CategoriesPath}/{categoryId}"));

            var statuses = responses.Select(response => response.StatusCode).ToArray();
            Assert.True(
                statuses is [HttpStatusCode.Created, HttpStatusCode.Conflict] or [HttpStatusCode.NotFound, HttpStatusCode.NoContent],
                $"Kết quả lạ: thêm {statuses[0]}, xoá {statuses[1]}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static object Body(
        long categoryId,
        string name,
        long salePrice,
        string? discountType = null,
        long? discountAmount = null,
        string? discountPercent = null,
        string? unit = null,
        bool allowsFractionalQuantity = false,
        bool requiresPriceAtSale = false,
        string costPrice = "0") =>
        new
        {
            categoryId,
            name,
            salePrice,
            discountType,
            discountAmount,
            discountPercent,
            unit,
            allowsFractionalQuantity,
            requiresPriceAtSale,
            costPrice,
            status = "ON_SALE",
        };

    private static int CodeNumber(string code) => int.Parse(code[2..], System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<long> CreateCategoryAsync(ApiTestClient owner)
    {
        var response = await owner.SendAsync(HttpMethod.Post, CategoriesPath, new { name = $"Danh mục {Guid.NewGuid():N}"[..40] });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return created.GetProperty("id").GetInt64();
    }

    private static async Task<(long Id, string Code)> CreateAsync(ApiTestClient owner, object body)
    {
        var response = await owner.SendAsync(HttpMethod.Post, ProductsPath, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return (created.GetProperty("id").GetInt64(), created.GetProperty("code").GetString()!);
    }

    private async Task<ApiTestClient> SignInOwnerAsync()
    {
        var client = new ApiTestClient(_app);
        await client.LoginAsync(await _auth.CreateUserAsync());
        return client;
    }

    // Một đơn lưu tạm có một dòng hàng của hàng hoá này (mục 9.3)
    private async Task InsertOrderLineAsync(long productId, long categoryId)
    {
        var key = Guid.NewGuid().ToString("N");
        await ExecuteAsync($"""
            WITH new_order AS (
                INSERT INTO orders (order_code, status, total_list_amount, total_line_amount, order_discount_amount, amount_due,
                    cash_received, change_amount, created_by_id, debt_amount, client_order_id, is_offline, version, business_line,
                    created_at, updated_at)
                VALUES ('D{key}'::varchar(20), 'DRAFT', 0, 0, 0, 0,
                    0, 0, (SELECT min(id) FROM users), 0, '{key}', false, 1, 'CAR_WASH', now(), now())
                RETURNING id)
            INSERT INTO order_lines (order_id, product_id, sort_order, category_id, category_name, parent_category_id,
                parent_category_name, product_code, product_name, quantity, unit_price, discounted_price, list_amount,
                line_amount, allocated_order_discount, net_revenue, unit_cost_price, cost_amount, created_at, updated_at)
            SELECT new_order.id, {productId}, 1, {categoryId}, 'Danh mục', NULL, NULL, 'SP', 'Thử', 1, 10000, 10000, 10000,
                10000, 0, 10000, 0, 0, now(), now()
            FROM new_order
            """);
    }

    private async Task<string[]> AuditActionsAsync(long productId) =>
        [.. await QueryStringsAsync("SELECT action FROM audit_logs WHERE entity_type = 'products' AND entity_id = @id ORDER BY id", productId)];

    private async Task<string[]> LoggedChangedFieldsAsync(long productId) =>
        [.. await QueryStringsAsync(
            "SELECT jsonb_object_keys(new_values) FROM audit_logs WHERE entity_type = 'products' AND entity_id = @id AND action = 'UPDATE_PRODUCT'",
            productId)];

    private async Task<List<string>> QueryStringsAsync(string sql, long productId)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", productId);
        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
