using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    parent_id = table.Column<long>(type: "bigint", nullable: true),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_hidden = table.Column<bool>(type: "boolean", nullable: false),
                    business_line = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categories", x => x.id);
                    table.CheckConstraint("ck_categories_business_line", "business_line IN ('CAR_WASH')");
                    table.CheckConstraint("ck_categories_not_own_parent", "parent_id IS NULL OR parent_id <> id");
                    table.ForeignKey(
                        name: "fk_categories_parent_id",
                        column: x => x.parent_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "counters",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    prefix = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    last_value = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_counters", x => x.id);
                    table.CheckConstraint("ck_counters_last_value", "last_value >= 0");
                });

            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unaccented_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    license_plate = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    can_owe_debt = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    business_line = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customers", x => x.id);
                    table.CheckConstraint("ck_customers_business_line", "business_line IN ('CAR_WASH')");
                    table.CheckConstraint("ck_customers_debtor_is_identifiable", "NOT can_owe_debt OR phone IS NOT NULL OR license_plate IS NOT NULL");
                });

            migrationBuilder.CreateTable(
                name: "devices",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    installation_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_devices", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "funds",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    bank_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    account_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    opening_balance = table.Column<long>(type: "bigint", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    business_line = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_funds", x => x.id);
                    table.CheckConstraint("ck_funds_business_line", "business_line IN ('CAR_WASH')");
                    table.CheckConstraint("ck_funds_default_is_bank_account", "NOT is_default OR kind = 'BANK_ACCOUNT'");
                    table.CheckConstraint("ck_funds_kind", "kind IN ('CASH', 'BANK_ACCOUNT')");
                });

            migrationBuilder.CreateTable(
                name: "shop_settings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shop_settings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    username = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    failed_login_count = table.Column<int>(type: "integer", nullable: false),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_failed_login_count", "failed_login_count >= 0");
                    table.CheckConstraint("ck_users_role", "role IN ('OWNER', 'CASHIER')");
                    table.CheckConstraint("ck_users_status", "status IN ('ACTIVE', 'LOCKED')");
                });

            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unaccented_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    sale_price = table.Column<long>(type: "bigint", nullable: false),
                    discount_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    discount_amount = table.Column<long>(type: "bigint", nullable: true),
                    discount_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    image_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    allows_fractional_quantity = table.Column<bool>(type: "boolean", nullable: false),
                    requires_price_at_sale = table.Column<bool>(type: "boolean", nullable: false),
                    is_stock_tracked = table.Column<bool>(type: "boolean", nullable: false),
                    stock_tracked_since = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    stock_quantity = table.Column<decimal>(type: "numeric(13,3)", precision: 13, scale: 3, nullable: false),
                    cost_price = table.Column<decimal>(type: "numeric(15,4)", precision: 15, scale: 4, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_products", x => x.id);
                    table.CheckConstraint("ck_products_discount_matches_type", "(discount_type IS NOT DISTINCT FROM 'AMOUNT') = (discount_amount IS NOT NULL) AND (discount_type IS NOT DISTINCT FROM 'PERCENT') = (discount_percent IS NOT NULL)");
                    table.CheckConstraint("ck_products_discount_range", "(discount_amount IS NULL OR discount_amount >= 0) AND (discount_percent IS NULL OR discount_percent BETWEEN 0 AND 100)");
                    table.CheckConstraint("ck_products_discount_type", "discount_type IN ('AMOUNT', 'PERCENT')");
                    table.CheckConstraint("ck_products_sale_price", "sale_price >= 0");
                    table.CheckConstraint("ck_products_status", "status IN ('ON_SALE', 'DISCONTINUED')");
                    table.CheckConstraint("ck_products_stock_tracked_since", "NOT is_stock_tracked OR stock_tracked_since IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_products_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_methods",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    default_fund_id = table.Column<long>(type: "bigint", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_methods", x => x.id);
                    table.CheckConstraint("ck_payment_methods_kind", "kind IN ('CASH', 'BANK_TRANSFER')");
                    table.ForeignKey(
                        name: "fk_payment_methods_default_fund_id",
                        column: x => x.default_fund_id,
                        principalTable: "funds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    actor_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: true),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entity_id = table.Column<long>(type: "bigint", nullable: false),
                    old_values = table.Column<string>(type: "jsonb", nullable: true),
                    new_values = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_logs", x => x.id);
                    table.CheckConstraint("ck_audit_logs_actor_type", "actor_type IN ('USER', 'ADMIN', 'SYSTEM')");
                    table.CheckConstraint("ck_audit_logs_user_matches_actor_type", "(actor_type = 'USER') = (user_id IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_audit_logs_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "orders",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    invoice_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    license_plate = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    customer_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    customer_phone = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    customer_unaccented_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    total_list_amount = table.Column<long>(type: "bigint", nullable: false),
                    total_line_amount = table.Column<long>(type: "bigint", nullable: false),
                    order_discount_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    order_discount_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    order_discount_amount = table.Column<long>(type: "bigint", nullable: false),
                    amount_due = table.Column<long>(type: "bigint", nullable: false),
                    cash_received = table.Column<long>(type: "bigint", nullable: false),
                    change_amount = table.Column<long>(type: "bigint", nullable: false),
                    created_by_id = table.Column<long>(type: "bigint", nullable: false),
                    collected_by_id = table.Column<long>(type: "bigint", nullable: true),
                    cancelled_by_id = table.Column<long>(type: "bigint", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    customer_id = table.Column<long>(type: "bigint", nullable: true),
                    debt_amount = table.Column<long>(type: "bigint", nullable: false),
                    cancel_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    client_order_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    payment_attempt_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true),
                    is_offline = table.Column<bool>(type: "boolean", nullable: false),
                    device_id = table.Column<long>(type: "bigint", nullable: true),
                    last_connected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    temporary_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    synced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    recreated_from_order_id = table.Column<long>(type: "bigint", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false),
                    business_line = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orders", x => x.id);
                    table.CheckConstraint("ck_orders_amounts", "total_list_amount >= 0 AND total_line_amount >= 0 AND order_discount_amount >= 0 AND amount_due >= 0 AND cash_received >= 0 AND change_amount >= 0 AND debt_amount >= 0");
                    table.CheckConstraint("ck_orders_business_line", "business_line IN ('CAR_WASH')");
                    table.CheckConstraint("ck_orders_cancellation", "(status = 'CANCELLED') = (cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL) AND (status <> 'CANCELLED' OR invoice_code IS NULL OR cancel_reason IS NOT NULL)");
                    table.CheckConstraint("ck_orders_completed_has_invoice", "status <> 'COMPLETED' OR (invoice_code IS NOT NULL AND payment_attempt_id IS NOT NULL AND collected_by_id IS NOT NULL AND completed_at IS NOT NULL)");
                    table.CheckConstraint("ck_orders_debt_has_customer", "debt_amount = 0 OR customer_id IS NOT NULL");
                    table.CheckConstraint("ck_orders_draft_has_no_invoice", "status <> 'DRAFT' OR (invoice_code IS NULL AND payment_attempt_id IS NULL AND completed_at IS NULL)");
                    table.CheckConstraint("ck_orders_offline_details", "is_offline = (device_id IS NOT NULL AND last_connected_at IS NOT NULL AND temporary_code IS NOT NULL AND synced_at IS NOT NULL)");
                    table.CheckConstraint("ck_orders_order_discount_matches_type", "(order_discount_type IS NOT DISTINCT FROM 'PERCENT') = (order_discount_percent IS NOT NULL) AND (order_discount_percent IS NULL OR order_discount_percent BETWEEN 0 AND 100)");
                    table.CheckConstraint("ck_orders_order_discount_type", "order_discount_type IN ('AMOUNT', 'PERCENT')");
                    table.CheckConstraint("ck_orders_status", "status IN ('DRAFT', 'COMPLETED', 'CANCELLED')");
                    table.CheckConstraint("ck_orders_version", "version >= 0");
                    table.ForeignKey(
                        name: "fk_orders_cancelled_by_id",
                        column: x => x.cancelled_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_collected_by_id",
                        column: x => x.collected_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_created_by_id",
                        column: x => x.created_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_device_id",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_recreated_from_order_id",
                        column: x => x.recreated_from_order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_documents",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    supplier_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    total_amount = table.Column<long>(type: "bigint", nullable: false),
                    fund_id = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cancel_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cancelled_by_id = table.Column<long>(type: "bigint", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by_id = table.Column<long>(type: "bigint", nullable: false),
                    idempotency_key = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stock_documents", x => x.id);
                    table.CheckConstraint("ck_stock_documents_cancellation", "(status = 'CANCELLED' AND cancel_reason IS NOT NULL AND cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL) OR (status <> 'CANCELLED' AND cancel_reason IS NULL AND cancelled_by_id IS NULL AND cancelled_at IS NULL)");
                    table.CheckConstraint("ck_stock_documents_fund_only_for_purchase", "fund_id IS NULL OR kind = 'PURCHASE'");
                    table.CheckConstraint("ck_stock_documents_kind", "kind IN ('PURCHASE', 'STOCKTAKE', 'OPENING')");
                    table.CheckConstraint("ck_stock_documents_status", "status IN ('ACTIVE', 'CANCELLED')");
                    table.CheckConstraint("ck_stock_documents_total_amount", "total_amount >= 0");
                    table.ForeignKey(
                        name: "fk_stock_documents_cancelled_by_id",
                        column: x => x.cancelled_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_documents_created_by_id",
                        column: x => x.created_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_documents_fund_id",
                        column: x => x.fund_id,
                        principalTable: "funds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_sessions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    device_id = table.Column<long>(type: "bigint", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    last_used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_sessions_device_id",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_sessions_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "debt_receipts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    payment_method_id = table.Column<long>(type: "bigint", nullable: false),
                    fund_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    cash_received = table.Column<long>(type: "bigint", nullable: false),
                    change_amount = table.Column<long>(type: "bigint", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_id = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cancel_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cancelled_by_id = table.Column<long>(type: "bigint", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    allocation_mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_debt_receipts", x => x.id);
                    table.CheckConstraint("ck_debt_receipts_allocation_mode", "allocation_mode IN ('OLDEST_FIRST', 'SINGLE_INVOICE')");
                    table.CheckConstraint("ck_debt_receipts_amounts", "amount > 0 AND cash_received >= 0 AND change_amount >= 0");
                    table.CheckConstraint("ck_debt_receipts_cancellation", "(status = 'CANCELLED' AND cancel_reason IS NOT NULL AND cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL) OR (status <> 'CANCELLED' AND cancel_reason IS NULL AND cancelled_by_id IS NULL AND cancelled_at IS NULL)");
                    table.CheckConstraint("ck_debt_receipts_status", "status IN ('ACTIVE', 'CANCELLED')");
                    table.ForeignKey(
                        name: "fk_debt_receipts_cancelled_by_id",
                        column: x => x.cancelled_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_debt_receipts_created_by_id",
                        column: x => x.created_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_debt_receipts_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_debt_receipts_fund_id",
                        column: x => x.fund_id,
                        principalTable: "funds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_debt_receipts_payment_method_id",
                        column: x => x.payment_method_id,
                        principalTable: "payment_methods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_lines",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    category_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    parent_category_id = table.Column<long>(type: "bigint", nullable: true),
                    parent_category_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    product_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    product_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: false),
                    unit_price = table.Column<long>(type: "bigint", nullable: false),
                    discount_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    discount_amount = table.Column<long>(type: "bigint", nullable: true),
                    discount_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    discounted_price = table.Column<long>(type: "bigint", nullable: false),
                    list_amount = table.Column<long>(type: "bigint", nullable: false),
                    line_amount = table.Column<long>(type: "bigint", nullable: false),
                    allocated_order_discount = table.Column<long>(type: "bigint", nullable: false),
                    net_revenue = table.Column<long>(type: "bigint", nullable: false),
                    unit_cost_price = table.Column<decimal>(type: "numeric(15,4)", precision: 15, scale: 4, nullable: false),
                    cost_amount = table.Column<long>(type: "bigint", nullable: false),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_lines", x => x.id);
                    table.CheckConstraint("ck_order_lines_amounts", "list_amount >= 0 AND line_amount >= 0 AND allocated_order_discount >= 0 AND net_revenue >= 0 AND cost_amount >= 0");
                    table.CheckConstraint("ck_order_lines_discount_matches_type", "(discount_type IS NOT DISTINCT FROM 'AMOUNT') = (discount_amount IS NOT NULL) AND (discount_type IS NOT DISTINCT FROM 'PERCENT') = (discount_percent IS NOT NULL)");
                    table.CheckConstraint("ck_order_lines_discount_range", "(discount_amount IS NULL OR discount_amount >= 0) AND (discount_percent IS NULL OR discount_percent BETWEEN 0 AND 100)");
                    table.CheckConstraint("ck_order_lines_discount_type", "discount_type IN ('AMOUNT', 'PERCENT', 'NEW_PRICE')");
                    table.CheckConstraint("ck_order_lines_discounted_price", "unit_price >= 0 AND discounted_price BETWEEN 0 AND unit_price");
                    table.CheckConstraint("ck_order_lines_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_order_lines_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_lines_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_lines_parent_category_id",
                        column: x => x.parent_category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_lines_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    payment_method_id = table.Column<long>(type: "bigint", nullable: false),
                    fund_id = table.Column<long>(type: "bigint", nullable: false),
                    payment_method_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => x.id);
                    table.CheckConstraint("ck_payments_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_payments_fund_id",
                        column: x => x.fund_id,
                        principalTable: "funds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payments_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payments_payment_method_id",
                        column: x => x.payment_method_id,
                        principalTable: "payment_methods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pending_orders",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    payment_attempt_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    client_order_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    temporary_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    seller_id = table.Column<long>(type: "bigint", nullable: false),
                    sender_id = table.Column<long>(type: "bigint", nullable: false),
                    device_id = table.Column<long>(type: "bigint", nullable: false),
                    amount_kept = table.Column<long>(type: "bigint", nullable: false),
                    server_amount_due = table.Column<long>(type: "bigint", nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    block_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: true),
                    resolved_by_id = table.Column<long>(type: "bigint", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pending_orders", x => x.id);
                    table.CheckConstraint("ck_pending_orders_recorded_has_order", "(status = 'RECORDED') = (order_id IS NOT NULL)");
                    table.CheckConstraint("ck_pending_orders_resolution", "(status = 'WAITING') = (resolved_by_id IS NULL AND resolved_at IS NULL)");
                    table.CheckConstraint("ck_pending_orders_status", "status IN ('WAITING', 'RECORDED', 'DISCARDED')");
                    table.ForeignKey(
                        name: "fk_pending_orders_device_id",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pending_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pending_orders_resolved_by_id",
                        column: x => x.resolved_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pending_orders_seller_id",
                        column: x => x.seller_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pending_orders_sender_id",
                        column: x => x.sender_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_document_lines",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    stock_document_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: false),
                    book_quantity = table.Column<decimal>(type: "numeric(13,3)", precision: 13, scale: 3, nullable: true),
                    unit_price = table.Column<long>(type: "bigint", nullable: false),
                    line_amount = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stock_document_lines", x => x.id);
                    table.CheckConstraint("ck_stock_document_lines_amounts", "quantity >= 0 AND unit_price >= 0 AND line_amount >= 0");
                    table.ForeignKey(
                        name: "fk_stock_document_lines_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_document_lines_stock_document_id",
                        column: x => x.stock_document_id,
                        principalTable: "stock_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_movements",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(13,3)", precision: 13, scale: 3, nullable: false),
                    unit_cost_price = table.Column<decimal>(type: "numeric(15,4)", precision: 15, scale: 4, nullable: false),
                    stock_quantity_after = table.Column<decimal>(type: "numeric(13,3)", precision: 13, scale: 3, nullable: false),
                    cost_price_after = table.Column<decimal>(type: "numeric(15,4)", precision: 15, scale: 4, nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: true),
                    stock_document_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stock_movements", x => x.id);
                    table.CheckConstraint("ck_stock_movements_kind", "kind IN ('SALE', 'SALE_CANCELLED', 'PURCHASE', 'PURCHASE_CANCELLED', 'STOCKTAKE', 'OPENING')");
                    table.CheckConstraint("ck_stock_movements_source_matches_kind", "(kind IN ('SALE', 'SALE_CANCELLED') AND order_id IS NOT NULL AND stock_document_id IS NULL) OR (kind NOT IN ('SALE', 'SALE_CANCELLED') AND stock_document_id IS NOT NULL AND order_id IS NULL)");
                    table.ForeignKey(
                        name: "fk_stock_movements_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_stock_document_id",
                        column: x => x.stock_document_id,
                        principalTable: "stock_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "debt_allocations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    debt_receipt_id = table.Column<long>(type: "bigint", nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_debt_allocations", x => x.id);
                    table.CheckConstraint("ck_debt_allocations_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_debt_allocations_debt_receipt_id",
                        column: x => x.debt_receipt_id,
                        principalTable: "debt_receipts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_debt_allocations_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fund_entries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    fund_id = table.Column<long>(type: "bigint", nullable: false),
                    direction = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: true),
                    payment_id = table.Column<long>(type: "bigint", nullable: true),
                    debt_receipt_id = table.Column<long>(type: "bigint", nullable: true),
                    debt_allocation_id = table.Column<long>(type: "bigint", nullable: true),
                    stock_document_id = table.Column<long>(type: "bigint", nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cancel_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cancelled_by_id = table.Column<long>(type: "bigint", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fund_entries", x => x.id);
                    table.CheckConstraint("ck_fund_entries_amount", "amount > 0");
                    table.CheckConstraint("ck_fund_entries_cancellation", "(status = 'CANCELLED' AND cancel_reason IS NOT NULL AND cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL) OR (status <> 'CANCELLED' AND cancel_reason IS NULL AND cancelled_by_id IS NULL AND cancelled_at IS NULL)");
                    table.CheckConstraint("ck_fund_entries_direction", "direction IN ('IN', 'OUT')");
                    table.CheckConstraint("ck_fund_entries_kind", "kind IN ('SALE', 'DEBT_COLLECTION', 'REFUND', 'STOCK_PURCHASE', 'OTHER_IN', 'OTHER_OUT', 'FUND_TRANSFER')");
                    table.CheckConstraint("ck_fund_entries_links_match_kind", "(kind = 'SALE' AND direction = 'IN' AND order_id IS NOT NULL AND payment_id IS NOT NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind = 'REFUND' AND direction = 'OUT' AND order_id IS NOT NULL AND (payment_id IS NULL) <> (debt_allocation_id IS NULL) AND debt_receipt_id IS NULL AND stock_document_id IS NULL) OR (kind = 'DEBT_COLLECTION' AND direction = 'IN' AND debt_receipt_id IS NOT NULL AND order_id IS NULL AND payment_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind = 'STOCK_PURCHASE' AND direction = 'OUT' AND stock_document_id IS NOT NULL AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL) OR (kind = 'OTHER_IN' AND direction = 'IN' AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind IN ('OTHER_OUT', 'FUND_TRANSFER') AND (kind = 'FUND_TRANSFER' OR direction = 'OUT') AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL)");
                    table.CheckConstraint("ck_fund_entries_status", "status IN ('ACTIVE', 'CANCELLED')");
                    table.ForeignKey(
                        name: "fk_fund_entries_cancelled_by_id",
                        column: x => x.cancelled_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fund_entries_created_by_id",
                        column: x => x.created_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fund_entries_debt_allocation_id",
                        column: x => x.debt_allocation_id,
                        principalTable: "debt_allocations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fund_entries_debt_receipt_id",
                        column: x => x.debt_receipt_id,
                        principalTable: "debt_receipts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fund_entries_fund_id",
                        column: x => x.fund_id,
                        principalTable: "funds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fund_entries_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fund_entries_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fund_entries_stock_document_id",
                        column: x => x.stock_document_id,
                        principalTable: "stock_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_entity_type_entity_id",
                table: "audit_logs",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_user_id",
                table: "audit_logs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_categories_parent_id",
                table: "categories",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ux_categories_business_line_parent_id_name",
                table: "categories",
                columns: new[] { "business_line", "parent_id", "name" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ux_counters_prefix",
                table: "counters",
                column: "prefix",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_debt_allocations_order_id",
                table: "debt_allocations",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ux_debt_allocations_debt_receipt_id_order_id",
                table: "debt_allocations",
                columns: new[] { "debt_receipt_id", "order_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_debt_receipts_cancelled_by_id",
                table: "debt_receipts",
                column: "cancelled_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_debt_receipts_created_by_id",
                table: "debt_receipts",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_debt_receipts_customer_id",
                table: "debt_receipts",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_debt_receipts_fund_id",
                table: "debt_receipts",
                column: "fund_id");

            migrationBuilder.CreateIndex(
                name: "ix_debt_receipts_payment_method_id",
                table: "debt_receipts",
                column: "payment_method_id");

            migrationBuilder.CreateIndex(
                name: "ux_debt_receipts_code",
                table: "debt_receipts",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_debt_receipts_idempotency_key",
                table: "debt_receipts",
                column: "idempotency_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_devices_code",
                table: "devices",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_devices_installation_id",
                table: "devices",
                column: "installation_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_fund_entries_cancelled_by_id",
                table: "fund_entries",
                column: "cancelled_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_fund_entries_created_by_id",
                table: "fund_entries",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_fund_entries_fund_id",
                table: "fund_entries",
                column: "fund_id");

            migrationBuilder.CreateIndex(
                name: "ix_fund_entries_order_id",
                table: "fund_entries",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_code_direction",
                table: "fund_entries",
                columns: new[] { "code", "direction" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_debt_allocation_id",
                table: "fund_entries",
                column: "debt_allocation_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_debt_receipt_id",
                table: "fund_entries",
                column: "debt_receipt_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_idempotency_key_direction",
                table: "fund_entries",
                columns: new[] { "idempotency_key", "direction" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_payment_id_kind",
                table: "fund_entries",
                columns: new[] { "payment_id", "kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_stock_document_id",
                table: "fund_entries",
                column: "stock_document_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_funds_business_line_cash",
                table: "funds",
                column: "business_line",
                unique: true,
                filter: "kind = 'CASH'");

            migrationBuilder.CreateIndex(
                name: "ux_funds_business_line_default",
                table: "funds",
                column: "business_line",
                unique: true,
                filter: "is_default");

            migrationBuilder.CreateIndex(
                name: "ix_order_lines_category_id",
                table: "order_lines",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_lines_order_id",
                table: "order_lines",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_lines_parent_category_id",
                table: "order_lines",
                column: "parent_category_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_lines_product_id",
                table: "order_lines",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_orders_cancelled_by_id",
                table: "orders",
                column: "cancelled_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_orders_collected_by_id",
                table: "orders",
                column: "collected_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_orders_created_by_id",
                table: "orders",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_orders_customer_id",
                table: "orders",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_orders_device_id",
                table: "orders",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "ux_orders_client_order_id",
                table: "orders",
                column: "client_order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_orders_invoice_code",
                table: "orders",
                column: "invoice_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_orders_order_code",
                table: "orders",
                column: "order_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_orders_payment_attempt_id",
                table: "orders",
                column: "payment_attempt_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_orders_recreated_from_order_id",
                table: "orders",
                column: "recreated_from_order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_methods_default_fund_id",
                table: "payment_methods",
                column: "default_fund_id");

            migrationBuilder.CreateIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_fund_id",
                table: "payments",
                column: "fund_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_order_id",
                table: "payments",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_payment_method_id",
                table: "payments",
                column: "payment_method_id");

            migrationBuilder.CreateIndex(
                name: "ix_pending_orders_client_order_id",
                table: "pending_orders",
                column: "client_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_pending_orders_device_id",
                table: "pending_orders",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "ix_pending_orders_order_id",
                table: "pending_orders",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_pending_orders_resolved_by_id",
                table: "pending_orders",
                column: "resolved_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_pending_orders_seller_id",
                table: "pending_orders",
                column: "seller_id");

            migrationBuilder.CreateIndex(
                name: "ix_pending_orders_sender_id",
                table: "pending_orders",
                column: "sender_id");

            migrationBuilder.CreateIndex(
                name: "ux_pending_orders_payment_attempt_id",
                table: "pending_orders",
                column: "payment_attempt_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_category_id",
                table: "products",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ux_products_code",
                table: "products",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_document_lines_product_id",
                table: "stock_document_lines",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_document_lines_stock_document_id",
                table: "stock_document_lines",
                column: "stock_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_documents_cancelled_by_id",
                table: "stock_documents",
                column: "cancelled_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_documents_created_by_id",
                table: "stock_documents",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_documents_fund_id",
                table: "stock_documents",
                column: "fund_id");

            migrationBuilder.CreateIndex(
                name: "ux_stock_documents_code",
                table: "stock_documents",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_stock_documents_idempotency_key",
                table: "stock_documents",
                column: "idempotency_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_order_id",
                table: "stock_movements",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_product_id",
                table: "stock_movements",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_stock_document_id",
                table: "stock_movements",
                column: "stock_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_user_id",
                table: "user_sessions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_user_sessions_device_id_open",
                table: "user_sessions",
                column: "device_id",
                unique: true,
                filter: "ended_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_user_sessions_token_hash",
                table: "user_sessions",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_username",
                table: "users",
                column: "username",
                unique: true);

            // Viết tay, không do dotnet ef sinh: mỗi loại mã một dòng bộ đếm (mục 9.3 bo_dem; mục 10 thiết kế source base).
            // Là cấu trúc của app, không phải dữ liệu của tiệm, nên nằm trong migration chứ không ở lệnh init
            migrationBuilder.Sql(
                """
                INSERT INTO counters (prefix, last_value, created_at, updated_at)
                SELECT prefix, 0, now(), now()
                FROM unnest(ARRAY['DH', 'HD', 'SP', 'PT', 'PC', 'CQ', 'TN', 'NK', 'KK', 'TD', 'TB']) AS prefix;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "counters");

            migrationBuilder.DropTable(
                name: "fund_entries");

            migrationBuilder.DropTable(
                name: "order_lines");

            migrationBuilder.DropTable(
                name: "pending_orders");

            migrationBuilder.DropTable(
                name: "shop_settings");

            migrationBuilder.DropTable(
                name: "stock_document_lines");

            migrationBuilder.DropTable(
                name: "stock_movements");

            migrationBuilder.DropTable(
                name: "user_sessions");

            migrationBuilder.DropTable(
                name: "debt_allocations");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "products");

            migrationBuilder.DropTable(
                name: "stock_documents");

            migrationBuilder.DropTable(
                name: "debt_receipts");

            migrationBuilder.DropTable(
                name: "orders");

            migrationBuilder.DropTable(
                name: "categories");

            migrationBuilder.DropTable(
                name: "payment_methods");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "customers");

            migrationBuilder.DropTable(
                name: "devices");

            migrationBuilder.DropTable(
                name: "funds");
        }
    }
}
