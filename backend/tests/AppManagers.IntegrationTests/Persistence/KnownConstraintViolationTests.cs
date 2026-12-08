using AppManagers.Host.Commands;
using AppManagers.Infrastructure.Persistence;
using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Common;
using CarWash.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Persistence;

/// <summary>
/// Hai máy ghi cùng lúc thì kiểm tra trong code có thể cùng qua, ràng buộc PostgreSQL chặn lần ghi sau.
/// Ràng buộc đã biết phải ra lỗi nghiệp vụ Conflict, không phải lỗi 500 (mục 5 thiết kế source base).
/// </summary>
public sealed class KnownConstraintViolationTests(MigratedDatabaseFixture database)
    : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly AppServices _services = new(database, services => services.AddSingleton<ICurrentUser>(new AdminCurrentUser()));

    [Fact]
    public async Task DuplicateUsernameBecomesUsernameTaken()
    {
        var username = $"user-{Guid.NewGuid():N}"[..30];
        await InsertUserAsync(username);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => InsertUserAsync(username));

        Assert.Equal(BusinessRuleKind.Conflict, error.Kind);
        Assert.Equal(UserErrors.UsernameTakenCode, error.Code);
    }

    [Fact]
    public async Task DuplicateCategoryNameBecomesCategoryNameTaken()
    {
        var name = $"Danh mục {Guid.NewGuid():N}";
        await InsertCategoryAsync(name);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => InsertCategoryAsync(name));

        Assert.Equal(BusinessRuleKind.Conflict, error.Kind);
        Assert.Equal(CategoryErrors.NameTakenCode, error.Code);
    }

    [Fact]
    public async Task DeletingAProductInAnOrderBecomesProductHasSales()
    {
        var productId = await InsertProductInAnOrderAsync();

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => RunWriteAsync(
            $"DELETE FROM products WHERE id = {productId}"));

        Assert.Equal(BusinessRuleKind.Conflict, error.Kind);
        Assert.Equal(ProductErrors.HasSalesCode, error.Code);
    }

    [Fact]
    public async Task UnknownConstraintStaysAnError()
    {
        // Tên trống vi phạm NOT NULL: không phải ràng buộc đã biết, nên vẫn là lỗi máy chủ để sửa code
        var error = await Assert.ThrowsAnyAsync<Exception>(() => InsertCategoryAsync(name: null));

        Assert.IsNotType<BusinessRuleException>(error);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    private Task<int> InsertUserAsync(string username) => RunWriteAsync($"""
        INSERT INTO users (username, last_name, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
        VALUES ('{username}', 'Thử', 'Người', 'hash', 'CASHIER', 'ACTIVE', 0, now(), now())
        """);

    private Task<int> InsertCategoryAsync(string? name) => RunWriteAsync($"""
        INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at)
        VALUES ({(name is null ? "NULL" : $"'{name}'")}, 1, false, 'CAR_WASH', now(), now())
        """);

    private async Task<long> InsertProductInAnOrderAsync()
    {
        var code = $"T{Random.Shared.Next(1, 9_999_999):D7}";
        await RunWriteAsync($"""
            INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at)
            VALUES ('Danh mục {code}', 1, false, 'CAR_WASH', now(), now());
            INSERT INTO products (code, category_id, name, unaccented_name, sale_price, allows_fractional_quantity,
                requires_price_at_sale, is_stock_tracked, stock_quantity, cost_price, status, created_at, updated_at)
            VALUES ('{code}', (SELECT id FROM categories WHERE name = 'Danh mục {code}'), 'Rửa {code}', 'rua {code}', 30000,
                false, false, false, 0, 0, 'ON_SALE', now(), now());
            """);
        var productId = await _services.RunAsync(services => services.GetRequiredService<AppDbContext>().Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM products WHERE code = {code}")
            .SingleAsync(TestContext.Current.CancellationToken));
        await InsertDraftOrderLineAsync(productId, code);
        return productId;
    }

    // Một đơn lưu tạm có một dòng hàng của hàng hoá này (mục 9.3), người tạo đơn là một thu ngân mới
    private async Task InsertDraftOrderLineAsync(long productId, string code)
    {
        var username = $"cashier-{code}".ToLowerInvariant();
        await InsertUserAsync(username);
        await RunWriteAsync($"""
            WITH new_order AS (
                INSERT INTO orders (order_code, status, total_list_amount, total_line_amount, order_discount_amount, amount_due,
                    cash_received, change_amount, created_by_id, debt_amount, client_order_id, is_offline, version, business_line,
                    created_at, updated_at)
                VALUES ('D{code}', 'DRAFT', 0, 0, 0, 0,
                    0, 0, (SELECT id FROM users WHERE username = '{username}'), 0, 'client-{code}', false, 1, 'CAR_WASH', now(), now())
                RETURNING id)
            INSERT INTO order_lines (order_id, product_id, sort_order, category_id, category_name, parent_category_id,
                parent_category_name, product_code, product_name, quantity, unit_price, discounted_price, list_amount,
                line_amount, allocated_order_discount, net_revenue, unit_cost_price, cost_amount, created_at, updated_at)
            SELECT new_order.id, {productId}, 1, (SELECT category_id FROM products WHERE id = {productId}), 'Danh mục', NULL,
                NULL, '{code}', 'Thử', 1, 10000, 10000, 10000, 10000, 0, 10000, 0, 0, now(), now()
            FROM new_order
            """);
    }

    private Task<int> RunWriteAsync(string sql) =>
        _services.RunAsync(services => services.GetRequiredService<IUnitOfWork>().RunInTransactionAsync(
            cancellationToken => services.GetRequiredService<AppDbContext>().Database.ExecuteSqlRawAsync(sql, cancellationToken),
            TestContext.Current.CancellationToken));
}
