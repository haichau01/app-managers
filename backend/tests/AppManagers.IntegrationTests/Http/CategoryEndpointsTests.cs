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
/// Danh mục qua HTTP với PostgreSQL thật (M10; F03, F04, F39). Các test trong lớp dùng chung cơ sở dữ liệu,
/// nên mỗi test đặt tên danh mục riêng.
/// </summary>
public sealed class CategoryEndpointsTests : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string CategoriesPath = "/api/car-wash/categories";

    // Đủ lần để hai yêu cầu thật sự chạy chồng lên nhau ít nhất một lần nếu thiếu khoá
    private const int ConcurrentRounds = 10;

    private readonly MigratedDatabaseFixture _database;
    private readonly AuthTestServices _auth;
    private readonly WebApplicationFactory<Program> _app;

    public CategoryEndpointsTests(MigratedDatabaseFixture database)
    {
        _database = database;
        _auth = new AuthTestServices(database);
        _app = new AppFactory().WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", database.AppConnectionString));
    }

    [Fact]
    public async Task ListShowsParentAndChildWithOnSaleProductCount()
    {
        using var owner = await SignInOwnerAsync();
        var parentName = UniqueName("Rửa xe");
        var parentId = await CreateAsync(owner, parentName);
        var childId = await CreateAsync(owner, "Xe máy", parentId);
        await InsertProductAsync(parentId, "ON_SALE");
        await InsertProductAsync(parentId, "DISCONTINUED");

        var list = await owner.GetJsonAsync(CategoriesPath);

        var parent = FindById(list, parentId);
        var child = FindById(list, childId);
        Assert.Equal(parentName, parent.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, parent.GetProperty("parentId").ValueKind);
        Assert.Equal(1, parent.GetProperty("onSaleProductCount").GetInt32());
        Assert.False(parent.GetProperty("isHidden").GetBoolean());
        Assert.Equal(parentId, child.GetProperty("parentId").GetInt64());
        Assert.Equal(1, child.GetProperty("sortOrder").GetInt32());
        Assert.Equal(
            ["id", "isHidden", "name", "onSaleProductCount", "parentId", "sortOrder"],
            parent.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
    }

    // M10: không trùng tên cùng cha, không phân biệt hoa thường
    [Fact]
    public async Task SameNameInAnotherCaseUnderTheSameParentIsAConflict()
    {
        using var owner = await SignInOwnerAsync();
        var name = UniqueName("Nhớt");
        await CreateAsync(owner, name);

        var response = await owner.SendAsync(HttpMethod.Post, CategoriesPath, new { name = name.ToUpperInvariant() });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CATEGORY_NAME_TAKEN", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // F39: tối đa 2 cấp
    [Fact]
    public async Task ChildOfAChildIsRejected()
    {
        using var owner = await SignInOwnerAsync();
        var parentId = await CreateAsync(owner, UniqueName("Phụ tùng"));
        var childId = await CreateAsync(owner, "Lốp", parentId);

        var response = await owner.SendAsync(HttpMethod.Post, CategoriesPath, new { name = "Lốp trước", parentId = childId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_PARENT_CATEGORY", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task RenameMoveAndHideAreSavedAndLogged()
    {
        using var owner = await SignInOwnerAsync();
        var parentName = UniqueName("Mỡ");
        var parentId = await CreateAsync(owner, parentName);
        var categoryId = await CreateAsync(owner, UniqueName("Mỡ bò"));
        var newName = UniqueName("Mỡ chịu nhiệt");

        var rename = await owner.SendAsync(HttpMethod.Put, $"{CategoriesPath}/{categoryId}/name", new { name = newName });
        var move = await owner.SendAsync(HttpMethod.Put, $"{CategoriesPath}/{categoryId}/parent", new { parentId });
        var hide = await owner.SendAsync(HttpMethod.Post, $"{CategoriesPath}/{categoryId}/hide");

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.NoContent, HttpStatusCode.NoContent], new[] { rename.StatusCode, move.StatusCode, hide.StatusCode });
        var category = FindById(await owner.GetJsonAsync(CategoriesPath), categoryId);
        Assert.Equal(newName, category.GetProperty("name").GetString());
        Assert.Equal(parentId, category.GetProperty("parentId").GetInt64());
        Assert.True(category.GetProperty("isHidden").GetBoolean());
        Assert.Equal(["CREATE_CATEGORY", "UPDATE_CATEGORY", "UPDATE_CATEGORY", "UPDATE_CATEGORY"], await AuditActionsAsync(categoryId));
        Assert.Equal(parentName, await LoggedNewParentNameAsync(categoryId));
    }

    [Fact]
    public async Task MoveUpSwapsWithTheCategoryAbove()
    {
        using var owner = await SignInOwnerAsync();
        var parentId = await CreateAsync(owner, UniqueName("Nước hoa"));
        var firstId = await CreateAsync(owner, "Hương chanh", parentId);
        var secondId = await CreateAsync(owner, "Hương bạc hà", parentId);

        var response = await owner.SendAsync(HttpMethod.Post, $"{CategoriesPath}/{secondId}/move-up");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var list = await owner.GetJsonAsync(CategoriesPath);
        Assert.Equal(1, FindById(list, secondId).GetProperty("sortOrder").GetInt32());
        Assert.Equal(2, FindById(list, firstId).GetProperty("sortOrder").GetInt32());
        Assert.Equal(["CREATE_CATEGORY", "REORDER_CATEGORY"], await AuditActionsAsync(secondId));
    }

    [Fact]
    public async Task EmptyCategoryNeverSoldIsDeleted()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateAsync(owner, UniqueName("Tạm"));

        var response = await owner.SendAsync(HttpMethod.Delete, $"{CategoriesPath}/{categoryId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var list = await owner.GetJsonAsync(CategoriesPath);
        Assert.DoesNotContain(list.EnumerateArray(), category => category.GetProperty("id").GetInt64() == categoryId);
        Assert.Contains("DELETE_CATEGORY", await AuditActionsAsync(categoryId));
    }

    // M10: "Danh mục còn 5 hàng hoá..."; hàng hoá ngừng bán cũng tính vì vẫn trỏ tới danh mục
    [Fact]
    public async Task CategoryWithProductsIsNotDeletedAndTellsHowMany()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateAsync(owner, UniqueName("Vá vỏ"));
        await InsertProductAsync(categoryId, "ON_SALE");
        await InsertProductAsync(categoryId, "DISCONTINUED");

        var response = await owner.SendAsync(HttpMethod.Delete, $"{CategoriesPath}/{categoryId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("CATEGORY_HAS_PRODUCTS", problem.GetProperty("code").GetString());
        Assert.Equal(2, problem.GetProperty("productCount").GetInt32());
    }

    [Fact]
    public async Task CategoryWithChildrenIsNotDeleted()
    {
        using var owner = await SignInOwnerAsync();
        var parentId = await CreateAsync(owner, UniqueName("Nước mát"));
        await CreateAsync(owner, "Nước mát xanh", parentId);

        var response = await owner.SendAsync(HttpMethod.Delete, $"{CategoriesPath}/{parentId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CATEGORY_HAS_CHILDREN", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // F04: đã từng bán thì chỉ ẩn được, kể cả khi đã chuyển hết hàng hoá đi
    [Fact]
    public async Task CategoryThatWasSoldIsNotDeleted()
    {
        using var owner = await SignInOwnerAsync();
        var categoryId = await CreateAsync(owner, UniqueName("Đã bán"));
        await InsertSoldLineAsync(categoryId, parentCategoryId: null);

        var response = await owner.SendAsync(HttpMethod.Delete, $"{CategoriesPath}/{categoryId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CATEGORY_HAS_SALES", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Dòng hàng bán ở danh mục con cũng giữ bản sao danh mục cha, báo cáo cấp 1 gộp theo đó (NT15)
    [Fact]
    public async Task ParentOfASoldCategoryIsNotDeleted()
    {
        using var owner = await SignInOwnerAsync();
        var parentId = await CreateAsync(owner, UniqueName("Cha đã bán"));
        var childId = await CreateAsync(owner, "Con", parentId);
        await InsertSoldLineAsync(childId, parentId);

        var response = await owner.SendAsync(HttpMethod.Delete, $"{CategoriesPath}/{parentId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CATEGORY_HAS_SALES", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task MissingCategoryIsNotFound()
    {
        using var owner = await SignInOwnerAsync();

        var response = await owner.SendAsync(HttpMethod.Put, $"{CategoriesPath}/999999/name", new { name = "Tên" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CATEGORY_NOT_FOUND", await ApiTestClient.ReadErrorCodeAsync(response));
    }

    // Bảng 2.2: thêm, sửa danh mục chỉ chủ tiệm; gọi thẳng API cũng bị chặn
    [Fact]
    public async Task CashierCannotListOrCreateCategories()
    {
        var cashierName = await _auth.CreateUserAsync();
        await _auth.MakeCashierAsync(cashierName);
        using var cashier = new ApiTestClient(_app);
        await cashier.LoginAsync(cashierName);

        var list = await cashier.GetAsync(CategoriesPath);
        var create = await cashier.SendAsync(HttpMethod.Post, CategoriesPath, new { name = UniqueName("Lạ") });

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    // Hai máy thêm cùng tên cùng lúc: một máy được, máy kia nhận câu báo trùng tên (không phải lỗi 500 của ràng buộc)
    [Fact]
    public async Task TwoOwnersAddingTheSameNameAtOnceGetOneCategory()
    {
        using var first = await SignInOwnerAsync();
        using var second = await SignInOwnerAsync();

        for (var round = 0; round < ConcurrentRounds; round++)
        {
            var body = new { name = UniqueName("Song song") };
            var responses = await Task.WhenAll(
                first.SendAsync(HttpMethod.Post, CategoriesPath, body),
                second.SendAsync(HttpMethod.Post, CategoriesPath, body));

            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], responses.Select(response => response.StatusCode).Order());
        }
    }

    // F39: máy A đặt X làm con của P cùng lúc máy B thêm con vào X. Thiếu khoá cây danh mục thì cả hai được, thành 3 cấp
    [Fact]
    public async Task MovingAndAddingAChildAtOnceNeverMakesThreeLevels()
    {
        using var first = await SignInOwnerAsync();
        using var second = await SignInOwnerAsync();

        for (var round = 0; round < ConcurrentRounds; round++)
        {
            var parentId = await CreateAsync(first, UniqueName("Cha"));
            var movingId = await CreateAsync(first, UniqueName("Giữa"));

            await Task.WhenAll(
                first.SendAsync(HttpMethod.Put, $"{CategoriesPath}/{movingId}/parent", new { parentId }),
                second.SendAsync(HttpMethod.Post, CategoriesPath, new { name = "Con", parentId = movingId }));

            Assert.Equal(0, await CountThirdLevelCategoriesAsync());
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _auth.DisposeAsync();
    }

    private static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..Math.Min(prefix.Length + 9, 50)];

    private static JsonElement FindById(JsonElement list, long categoryId) =>
        list.EnumerateArray().Single(category => category.GetProperty("id").GetInt64() == categoryId);

    private static async Task<long> CreateAsync(ApiTestClient owner, string name, long? parentId = null)
    {
        var response = await owner.SendAsync(HttpMethod.Post, CategoriesPath, new { name, parentId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return created.GetProperty("id").GetInt64();
    }

    private async Task<ApiTestClient> SignInOwnerAsync()
    {
        var client = new ApiTestClient(_app);
        await client.LoginAsync(await _auth.CreateUserAsync());
        return client;
    }

    private async Task InsertProductAsync(long categoryId, string status) =>
        await ExecuteAsync($"""
            INSERT INTO products (code, category_id, name, unaccented_name, sale_price, allows_fractional_quantity,
                requires_price_at_sale, is_stock_tracked, stock_quantity, cost_price, status, created_at, updated_at)
            VALUES ('T{Guid.NewGuid():N}'::varchar(20), {categoryId}, 'Thử', 'thu', 10000, false,
                false, false, 0, 0, '{status}', now(), now())
            """);

    // Một đơn lưu tạm có một dòng hàng; dòng hàng giữ bản sao danh mục và danh mục cha lúc bán (mục 9.3)
    private async Task InsertSoldLineAsync(long categoryId, long? parentCategoryId)
    {
        var key = Guid.NewGuid().ToString("N");
        await InsertProductAsync(categoryId, "ON_SALE");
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
            SELECT new_order.id, (SELECT max(id) FROM products WHERE category_id = {categoryId}), 1, {categoryId}, 'Danh mục',
                {parentCategoryId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "NULL"}, NULL, 'SP', 'Thử', 1, 10000, 10000, 10000,
                10000, 0, 10000, 0, 0, now(), now()
            FROM new_order
            """);
    }

    private async Task<string[]> AuditActionsAsync(long categoryId)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT action FROM audit_logs WHERE entity_type = 'categories' AND entity_id = @id ORDER BY id",
            connection);
        command.Parameters.AddWithValue("id", categoryId);
        var actions = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            actions.Add(reader.GetString(0));
        }

        return [.. actions];
    }

    // Màn nhật ký hiện tên danh mục cha, không chỉ id
    private async Task<string?> LoggedNewParentNameAsync(long categoryId)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT new_values->>'parentName' FROM audit_logs WHERE entity_type = 'categories' AND entity_id = @id AND new_values->>'parentName' IS NOT NULL",
            connection);
        command.Parameters.AddWithValue("id", categoryId);
        return (string?)await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }

    private async Task<long> CountThirdLevelCategoriesAsync()
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM categories child JOIN categories parent ON child.parent_id = parent.id WHERE parent.parent_id IS NOT NULL",
            connection);
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
