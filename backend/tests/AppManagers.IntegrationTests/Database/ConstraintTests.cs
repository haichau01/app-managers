using Npgsql;

namespace AppManagers.IntegrationTests.Database;

/// <summary>
/// Ràng buộc của mục 9.3 chặn được dữ liệu sai ngay trong PostgreSQL, lớp chặn cuối sau Domain và use case.
/// Mỗi test chạy trong một transaction rồi huỷ, để không để lại dữ liệu cho test khác.
/// Mỗi ràng buộc có một ca ghi đúng đi kèm, để chắc rằng ràng buộc không chặn cả dữ liệu đúng.
/// </summary>
public sealed class ConstraintTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>
{
    private const string CheckViolation = "23514";
    private const string UniqueViolation = "23505";

    // Dữ liệu nền cho các ca: một chủ tiệm, một quỹ tiền mặt, một danh mục, một hàng hoá
    private const string Setup = """
        INSERT INTO users (username, last_name, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
        VALUES ('owner', 'Chủ', 'Tiệm', 'hash', 'OWNER', 'ACTIVE', 0, now(), now());
        INSERT INTO funds (name, kind, opening_balance, start_date, is_default, is_active, business_line, created_at, updated_at)
        VALUES ('Tiền mặt', 'CASH', 0, current_date, false, true, 'CAR_WASH', now(), now());
        INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at)
        VALUES ('Rửa xe', 1, false, 'CAR_WASH', now(), now());
        INSERT INTO products (code, category_id, name, unaccented_name, sale_price, allows_fractional_quantity,
            requires_price_at_sale, is_stock_tracked, stock_quantity, cost_price, status, created_at, updated_at)
        VALUES ('SP000001', (SELECT id FROM categories), 'Rửa xe máy', 'rua xe may', 30000, false,
            false, false, 0, 0, 'ON_SALE', now(), now());
        """;

    private const string OwnerId = "(SELECT id FROM users WHERE username = 'owner')";
    private const string CashFundId = "(SELECT id FROM funds WHERE kind = 'CASH')";
    private const string ProductId = "(SELECT id FROM products WHERE code = 'SP000001')";
    private const string CarWashCategoryId = "(SELECT id FROM categories WHERE name = 'Rửa xe')";
    private const string CategoryNameIndex = "ux_categories_name_business_line_parent_id";

    [Theory]
    [InlineData("ADMIN", "NULL")]
    [InlineData("SYSTEM", "NULL")]
    [InlineData("USER", OwnerId)]
    public async Task AuditLogAcceptsUserOnlyForUserActions(string actorType, string userId)
    {
        await AssertAcceptedAsync(InsertAuditLog(actorType, userId));
    }

    [Theory]
    [InlineData("USER", "NULL")]
    [InlineData("ADMIN", OwnerId)]
    public async Task AuditLogRejectsUserNotMatchingActorType(string actorType, string userId)
    {
        await AssertRejectedAsync(InsertAuditLog(actorType, userId), CheckViolation, "ck_audit_logs_user_matches_actor_type");
    }

    [Fact]
    public async Task EnumColumnRejectsValueOutsideTheGlossary()
    {
        await AssertRejectedAsync(InsertAuditLog("ROBOT", "NULL"), CheckViolation, "ck_audit_logs_actor_type");
    }

    // T19: tên đăng nhập lưu chữ thường, nên "Owner" không lọt qua chỉ mục không trùng bên cạnh "owner"
    [Fact]
    public async Task UsernameWithUpperCaseIsRejected()
    {
        const string upperCaseUsername = """
            INSERT INTO users (username, last_name, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
            VALUES ('Owner', 'Chủ', 'Tiệm hai', 'hash', 'OWNER', 'ACTIVE', 0, now(), now())
            """;

        await AssertRejectedAsync(upperCaseUsername, CheckViolation, "ck_users_username_lower_case");
    }

    // Mục 9.3 (1.15): tên bắt buộc
    [Fact]
    public async Task BlankFirstNameIsRejected()
    {
        const string blankFirstName = """
            INSERT INTO users (username, last_name, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
            VALUES ('owner2', 'Nguyễn', '  ', 'hash', 'OWNER', 'ACTIVE', 0, now(), now())
            """;

        await AssertRejectedAsync(blankFirstName, CheckViolation, "ck_users_first_name_not_blank");
    }

    // Họ trống phải lưu NULL, để ghép họ tên không ra dấu cách thừa ở đầu
    [Fact]
    public async Task BlankLastNameIsRejected()
    {
        const string blankLastName = """
            INSERT INTO users (username, last_name, first_name, password_hash, role, status, failed_login_count, created_at, updated_at)
            VALUES ('owner2', '', 'Lan', 'hash', 'OWNER', 'ACTIVE', 0, now(), now())
            """;

        await AssertRejectedAsync(blankLastName, CheckViolation, "ck_users_last_name_not_blank");
    }

    [Fact]
    public async Task TopLevelCategoriesCannotShareAName()
    {
        // Danh mục cha có parent_id trống; mặc định PostgreSQL coi hai giá trị trống là khác nhau
        await AssertRejectedAsync(InsertCategory("Rửa xe", "NULL"), UniqueViolation, CategoryNameIndex);
    }

    // M10: không trùng tên, không phân biệt hoa thường
    [Theory]
    [InlineData("rửa xe")]
    [InlineData("RỬA XE")]
    public async Task CategoryNameDifferingOnlyInCaseIsRejected(string name)
    {
        await AssertRejectedAsync(InsertCategory(name, "NULL"), UniqueViolation, CategoryNameIndex);
    }

    // Dấu làm đổi nghĩa tiếng Việt nên vẫn là tên khác
    [Fact]
    public async Task CategoryNameDifferingInDiacriticsIsAccepted()
    {
        await AssertAcceptedAsync(InsertCategory("Rua xe", "NULL"));
    }

    [Fact]
    public async Task ChildCategoryMayShareANameWithAnotherParentsChild()
    {
        await AssertAcceptedAsync($"""
            INSERT INTO categories (name, sort_order, is_hidden, business_line, created_at, updated_at)
            VALUES ('Vá vỏ', 2, false, 'CAR_WASH', now(), now());
            {InsertCategory("Xe máy", CarWashCategoryId)};
            {InsertCategory("Xe máy", "(SELECT id FROM categories WHERE name = 'Vá vỏ')")}
            """);
    }

    [Fact]
    public async Task ChildCategoriesOfOneParentCannotShareANameInAnyCase()
    {
        await AssertRejectedAsync(
            $"{InsertCategory("Xe máy", CarWashCategoryId)}; {InsertCategory("XE MÁY", CarWashCategoryId)}",
            UniqueViolation,
            CategoryNameIndex);
    }

    [Theory]
    [InlineData("NULL", "NULL", "NULL")]
    [InlineData("'AMOUNT'", "5000", "NULL")]
    [InlineData("'PERCENT'", "NULL", "10")]
    public async Task ProductAcceptsDiscountMatchingItsType(string discountType, string amount, string percent)
    {
        await AssertAcceptedAsync(UpdateProductDiscount(discountType, amount, percent));
    }

    [Theory]
    [InlineData("NULL", "5000", "NULL")]
    [InlineData("'AMOUNT'", "NULL", "NULL")]
    [InlineData("'PERCENT'", "5000", "NULL")]
    public async Task ProductRejectsDiscountNotMatchingItsType(string discountType, string amount, string percent)
    {
        await AssertRejectedAsync(UpdateProductDiscount(discountType, amount, percent), CheckViolation, "ck_products_discount_matches_type");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("999999999")]
    public async Task ProductAcceptsSalePriceWithinRange(string salePrice)
    {
        await AssertAcceptedAsync($"UPDATE products SET sale_price = {salePrice}");
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1000000000")]
    public async Task ProductRejectsSalePriceOutsideRange(string salePrice)
    {
        await AssertRejectedAsync($"UPDATE products SET sale_price = {salePrice}", CheckViolation, "ck_products_sale_price");
    }

    [Fact]
    public async Task ProductAcceptsAmountDiscountEqualToSalePrice()
    {
        await AssertAcceptedAsync(UpdateProductDiscount("'AMOUNT'", "30000", "NULL"));
    }

    [Fact]
    public async Task ProductRejectsAmountDiscountAboveSalePrice()
    {
        await AssertRejectedAsync(
            UpdateProductDiscount("'AMOUNT'", "30001", "NULL"),
            CheckViolation,
            "ck_products_discount_within_sale_price");
    }

    // T34: nhập giá khi bán thì không có giảm giá mặc định
    [Fact]
    public async Task PriceAtSaleProductWithoutDiscountIsAccepted()
    {
        await AssertAcceptedAsync("UPDATE products SET requires_price_at_sale = true");
    }

    [Fact]
    public async Task PriceAtSaleProductWithDiscountIsRejected()
    {
        var discountThenPriceAtSale = UpdateProductDiscount("'PERCENT'", "NULL", "10") + "; UPDATE products SET requires_price_at_sale = true";

        await AssertRejectedAsync(discountThenPriceAtSale, CheckViolation, "ck_products_price_at_sale_without_discount");
    }

    [Fact]
    public async Task SecondCashFundIsRejected()
    {
        const string secondCashFund = """
            INSERT INTO funds (name, kind, opening_balance, start_date, is_default, is_active, business_line, created_at, updated_at)
            VALUES ('Tiền mặt 2', 'CASH', 0, current_date, false, true, 'CAR_WASH', now(), now())
            """;

        await AssertRejectedAsync(secondCashFund, UniqueViolation, "ux_funds_business_line_cash");
    }

    [Fact]
    public async Task SecondDefaultBankAccountIsRejected()
    {
        const string twoDefaultAccounts = """
            INSERT INTO funds (name, kind, opening_balance, start_date, is_default, is_active, business_line, created_at, updated_at)
            VALUES ('Tài khoản A', 'BANK_ACCOUNT', 0, current_date, true, true, 'CAR_WASH', now(), now()),
                   ('Tài khoản B', 'BANK_ACCOUNT', 0, current_date, true, true, 'CAR_WASH', now(), now())
            """;

        await AssertRejectedAsync(twoDefaultAccounts, UniqueViolation, "ux_funds_business_line_default");
    }

    [Theory]
    [InlineData("OUT", "OTHER_OUT")]
    [InlineData("IN", "OTHER_IN")]
    [InlineData("OUT", "FUND_TRANSFER")]
    [InlineData("IN", "FUND_TRANSFER")]
    public async Task ManualFundEntryWithoutLinksIsAccepted(string direction, string kind)
    {
        await AssertAcceptedAsync(InsertFundEntry(direction, kind, orderId: "NULL", paymentId: "NULL", debtAllocationId: "NULL"));
    }

    [Theory]
    // Bán hàng phải trỏ tới đơn và khoản thanh toán
    [InlineData("IN", "SALE", "NULL", "NULL", "NULL")]
    // Chiều tiền sai với loại
    [InlineData("IN", "OTHER_OUT", "NULL", "NULL", "NULL")]
    [InlineData("OUT", "DEBT_COLLECTION", "NULL", "NULL", "NULL")]
    // Hoàn tiền trỏ tới cả khoản thanh toán lẫn phân bổ thu nợ (id giả: CHECK chạy trước khoá ngoại)
    [InlineData("OUT", "REFUND", "1", "1", "1")]
    public async Task FundEntryWithLinksNotMatchingItsKindIsRejected(
        string direction, string kind, string orderId, string paymentId, string debtAllocationId)
    {
        await AssertRejectedAsync(
            InsertFundEntry(direction, kind, orderId, paymentId, debtAllocationId),
            CheckViolation,
            "ck_fund_entries_links_match_kind");
    }

    [Fact]
    public async Task CancelledFundEntryWithoutReasonIsRejected()
    {
        var cancelledWithoutReason = $"""
            INSERT INTO fund_entries (code, fund_id, direction, kind, amount, occurred_at, description, status,
                cancelled_by_id, cancelled_at, created_by_id, created_at, updated_at)
            VALUES ('PC000001', {CashFundId}, 'OUT', 'OTHER_OUT', 10000, now(), 'Mua nước', 'CANCELLED',
                {OwnerId}, now(), {OwnerId}, now(), now())
            """;

        await AssertRejectedAsync(cancelledWithoutReason, CheckViolation, "ck_fund_entries_cancellation");
    }

    [Fact]
    public async Task CompletedOrderWithoutInvoiceCodeIsRejected()
    {
        var completedWithoutInvoice = $"""
            INSERT INTO orders (order_code, status, total_list_amount, total_line_amount, order_discount_amount, amount_due,
                cash_received, change_amount, created_by_id, collected_by_id, completed_at, debt_amount, client_order_id,
                payment_attempt_id, is_offline, version, business_line, created_at, updated_at)
            VALUES ('DH000001', 'COMPLETED', 30000, 30000, 0, 30000,
                30000, 0, {OwnerId}, {OwnerId}, now(), 0, 'client-order-1',
                'attempt-1', false, 1, 'CAR_WASH', now(), now())
            """;

        await AssertRejectedAsync(completedWithoutInvoice, CheckViolation, "ck_orders_completed_has_invoice");
    }

    [Fact]
    public async Task OrderWithDebtButNoCustomerIsRejected()
    {
        var debtWithoutCustomer = $"""
            INSERT INTO orders (order_code, invoice_code, status, total_list_amount, total_line_amount, order_discount_amount,
                amount_due, cash_received, change_amount, created_by_id, collected_by_id, completed_at, debt_amount,
                client_order_id, payment_attempt_id, is_offline, version, business_line, created_at, updated_at)
            VALUES ('DH000001', 'HD000001', 'COMPLETED', 30000, 30000, 0,
                30000, 0, 0, {OwnerId}, {OwnerId}, now(), 30000,
                'client-order-1', 'attempt-1', false, 1, 'CAR_WASH', now(), now())
            """;

        await AssertRejectedAsync(debtWithoutCustomer, CheckViolation, "ck_orders_debt_has_customer");
    }

    [Fact]
    public async Task DebtReceiptRejectsUnknownAllocationMode()
    {
        // Id giả: CHECK chạy trước khoá ngoại
        const string unknownMode = """
            INSERT INTO debt_receipts (code, customer_id, payment_method_id, fund_id, amount, cash_received, change_amount,
                occurred_at, created_by_id, status, idempotency_key, allocation_mode, created_at, updated_at)
            VALUES ('TN000001', 1, 1, 1, 10000, 0, 0, now(), 1, 'ACTIVE', 'key-1', 'NEWEST_FIRST', now(), now())
            """;

        await AssertRejectedAsync(unknownMode, CheckViolation, "ck_debt_receipts_allocation_mode");
    }

    [Fact]
    public async Task SaleStockMovementFromStockDocumentIsRejected()
    {
        var saleFromDocument = $"""
            INSERT INTO stock_movements (product_id, kind, quantity, unit_cost_price, stock_quantity_after, cost_price_after,
                stock_document_id, created_at)
            VALUES ({ProductId}, 'SALE', -1, 0, -1, 0, 1, now())
            """;

        await AssertRejectedAsync(saleFromDocument, CheckViolation, "ck_stock_movements_source_matches_kind");
    }

    [Theory]
    [InlineData("OUT", "OTHER_OUT")]
    [InlineData("IN", "OTHER_IN")]
    [InlineData("OUT", "FUND_TRANSFER")]
    public async Task ManualFundEntryWithoutIdempotencyKeyIsRejected(string direction, string kind)
    {
        var withoutKey = $"""
            INSERT INTO fund_entries (code, fund_id, direction, kind, amount, occurred_at, description, status,
                created_by_id, created_at, updated_at)
            VALUES ('PC000001', {CashFundId}, '{direction}', '{kind}', 10000, now(), 'Thử', 'ACTIVE', {OwnerId}, now(), now())
            """;

        await AssertRejectedAsync(withoutKey, CheckViolation, "ck_fund_entries_manual_has_idempotency_key");
    }

    [Fact]
    public async Task FundTransferEndsShareCodeAndIdempotencyKey()
    {
        await AssertAcceptedAsync($"""
            {InsertFundEntry("OUT", "FUND_TRANSFER", "NULL", "NULL", "NULL")};
            {InsertFundEntry("IN", "FUND_TRANSFER", "NULL", "NULL", "NULL")};
            """);
    }

    // Chỉ hai đầu của một lần chuyển quỹ được chung mã (mục 9.3)
    [Fact]
    public async Task EntriesThatAreNotTransfersCannotShareCode()
    {
        var sameCodeOtherDirection = $"""
            {InsertFundEntry("IN", "OTHER_IN", "NULL", "NULL", "NULL")};
            INSERT INTO fund_entries (code, fund_id, direction, kind, amount, occurred_at, description, status,
                idempotency_key, created_by_id, created_at, updated_at)
            VALUES ('PT000001', {CashFundId}, 'OUT', 'OTHER_OUT', 10000, now(), 'Thử', 'ACTIVE', 'key-2', {OwnerId}, now(), now())
            """;

        await AssertRejectedAsync(sameCodeOtherDirection, UniqueViolation, "ux_fund_entries_code");
    }

    [Theory]
    // Thối nhiều hơn khách đưa
    [InlineData("30000", "30000", "40000", "0", "NULL", "0", "ck_orders_change_within_cash")]
    // Ghi nợ nhiều hơn phải trả
    [InlineData("30000", "0", "0", "40000", "NULL", "0", "ck_orders_debt_within_amount_due")]
    // Phải trả khác tổng thành tiền − giảm cả đơn
    [InlineData("25000", "25000", "0", "0", "NULL", "0", "ck_orders_amount_due_matches_lines")]
    // Có số tiền giảm cả đơn mà không có kiểu giảm
    [InlineData("25000", "25000", "0", "0", "NULL", "5000", "ck_orders_no_discount_type_no_discount")]
    public async Task CompletedOrderWithInconsistentAmountsIsRejected(
        string amountDue, string cashReceived, string changeAmount, string debtAmount,
        string orderDiscountType, string orderDiscountAmount, string expectedConstraint)
    {
        // Khách id 1 là id giả: CHECK chạy trước khoá ngoại
        var order = $"""
            INSERT INTO orders (order_code, invoice_code, status, total_list_amount, total_line_amount, order_discount_type,
                order_discount_amount, amount_due, cash_received, change_amount, created_by_id, collected_by_id, completed_at,
                debt_amount, customer_id, client_order_id, payment_attempt_id, is_offline, version, business_line, created_at, updated_at)
            VALUES ('DH000001', 'HD000001', 'COMPLETED', 30000, 30000, {orderDiscountType},
                {orderDiscountAmount}, {amountDue}, {cashReceived}, {changeAmount}, {OwnerId}, {OwnerId}, now(),
                {debtAmount}, 1, 'client-order-1', 'attempt-1', false, 1, 'CAR_WASH', now(), now())
            """;

        await AssertRejectedAsync(order, CheckViolation, expectedConstraint);
    }

    [Fact]
    public async Task DraftOrderWithMoneyIsRejected()
    {
        var draftWithCash = $"""
            INSERT INTO orders (order_code, status, total_list_amount, total_line_amount, order_discount_amount, amount_due,
                cash_received, change_amount, created_by_id, debt_amount, client_order_id, is_offline, version, business_line,
                created_at, updated_at)
            VALUES ('DH000001', 'DRAFT', 30000, 30000, 0, 30000,
                30000, 0, {OwnerId}, 0, 'client-order-1', false, 1, 'CAR_WASH', now(), now())
            """;

        await AssertRejectedAsync(draftWithCash, CheckViolation, "ck_orders_draft_has_no_money");
    }

    [Theory]
    [InlineData("SALE", "1")]
    [InlineData("SALE_CANCELLED", "-1")]
    public async Task SaleMovementWithWrongSignIsRejected(string kind, string quantity)
    {
        // Đơn id 1 là id giả: CHECK chạy trước khoá ngoại
        var wrongSign = $"""
            INSERT INTO stock_movements (product_id, kind, quantity, unit_cost_price, stock_quantity_after, cost_price_after,
                order_id, created_at)
            VALUES ({ProductId}, '{kind}', {quantity}, 0, 0, 0, 1, now())
            """;

        await AssertRejectedAsync(wrongSign, CheckViolation, "ck_stock_movements_quantity_sign_matches_kind");
    }

    [Fact]
    public async Task StocktakeWithAmountIsRejected()
    {
        var stocktakeWithAmount = $"""
            INSERT INTO stock_documents (code, kind, total_amount, status, created_by_id, idempotency_key, created_at, updated_at)
            VALUES ('KK000001', 'STOCKTAKE', 1000, 'ACTIVE', {OwnerId}, 'key-1', now(), now())
            """;

        await AssertRejectedAsync(stocktakeWithAmount, CheckViolation, "ck_stock_documents_stocktake_has_no_amount");
    }

    [Fact]
    public async Task DebtReceiptMustRecordOnlyTheAmountKept()
    {
        // Khách đưa 20.000đ, thối 5.000đ thì số thực giữ là 15.000đ, không phải 10.000đ (mục 6.5, quy tắc 3)
        const string wrongAmountKept = """
            INSERT INTO debt_receipts (code, customer_id, payment_method_id, fund_id, amount, cash_received, change_amount,
                occurred_at, created_by_id, status, idempotency_key, allocation_mode, created_at, updated_at)
            VALUES ('TN000001', 1, 1, 1, 10000, 20000, 5000, now(), 1, 'ACTIVE', 'key-1', 'OLDEST_FIRST', now(), now())
            """;

        await AssertRejectedAsync(wrongAmountKept, CheckViolation, "ck_debt_receipts_change");
    }

    [Fact]
    public async Task CashDebtReceiptWithoutChangeMustKeepWhatWasReceived()
    {
        // Tiền mặt không thối thì số thực giữ bằng tiền khách đưa (mục 6.5, quy tắc 3)
        const string wrongAmountKept = """
            INSERT INTO debt_receipts (code, customer_id, payment_method_id, fund_id, amount, cash_received, change_amount,
                occurred_at, created_by_id, status, idempotency_key, allocation_mode, created_at, updated_at)
            VALUES ('TN000001', 1, 1, 1, 10000, 20000, 0, now(), 1, 'ACTIVE', 'key-1', 'OLDEST_FIRST', now(), now())
            """;

        await AssertRejectedAsync(wrongAmountKept, CheckViolation, "ck_debt_receipts_change");
    }

    [Fact]
    public async Task DeletingAProductUsedByAMovementIsRejected()
    {
        var movementThenDelete = $"""
            INSERT INTO stock_documents (code, kind, total_amount, status, created_by_id, idempotency_key, created_at, updated_at)
            VALUES ('TD000001', 'OPENING', 0, 'ACTIVE', {OwnerId}, 'key-1', now(), now());
            INSERT INTO stock_movements (product_id, kind, quantity, unit_cost_price, stock_quantity_after, cost_price_after,
                stock_document_id, created_at)
            VALUES ({ProductId}, 'OPENING', 5, 0, 5, 0, (SELECT id FROM stock_documents), now());
            DELETE FROM products;
            """;

        await AssertRejectedAsync(movementThenDelete, "23503", "fk_stock_movements_product_id");
    }

    private static string InsertAuditLog(string actorType, string userId) => $"""
        INSERT INTO audit_logs (actor_type, user_id, action, entity_type, entity_id, created_at)
        VALUES ('{actorType}', {userId}, 'TEST', 'products', 1, now())
        """;

    private static string InsertCategory(string name, string parentId) => $"""
        INSERT INTO categories (name, parent_id, sort_order, is_hidden, business_line, created_at, updated_at)
        VALUES ('{name}', {parentId}, 9, false, 'CAR_WASH', now(), now())
        """;

    private static string UpdateProductDiscount(string discountType, string amount, string percent) => $"""
        UPDATE products SET discount_type = {discountType}, discount_amount = {amount}, discount_percent = {percent}
        """;

    private static string InsertFundEntry(string direction, string kind, string orderId, string paymentId, string debtAllocationId) => $"""
        INSERT INTO fund_entries (code, fund_id, direction, kind, amount, occurred_at, description, order_id, payment_id,
            debt_allocation_id, status, idempotency_key, created_by_id, created_at, updated_at)
        VALUES ('PT000001', {CashFundId}, '{direction}', '{kind}', 10000, now(), 'Thử', {orderId}, {paymentId},
            {debtAllocationId}, 'ACTIVE', 'key-1', {OwnerId}, now(), now())
        """;

    private async Task AssertAcceptedAsync(string sql)
    {
        await RunInRolledBackTransactionAsync(sql);
    }

    private async Task AssertRejectedAsync(string sql, string expectedSqlState, string expectedConstraint)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() => RunInRolledBackTransactionAsync(sql));

        Assert.Equal(expectedSqlState, exception.SqlState);
        Assert.Equal(expectedConstraint, exception.ConstraintName);
    }

    private async Task RunInRolledBackTransactionAsync(string sql)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using var setup = new NpgsqlCommand(Setup, connection, transaction);
        await setup.ExecuteNonQueryAsync(cancellationToken);

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);

        await transaction.RollbackAsync(cancellationToken);
    }
}
