using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_order_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_stock_document_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ux_rental_rooms_code_property_id",
                schema: "rental",
                table: "rooms");

            migrationBuilder.DropIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "ux_rental_leases_room_id_active",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropIndex(
                name: "ux_rental_funds_name_property_id",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropIndex(
                name: "ux_funds_name_business_line",
                table: "funds");

            migrationBuilder.DropIndex(
                name: "ux_expense_types_name",
                table: "expense_types");

            migrationBuilder.DropIndex(
                name: "ux_categories_name_business_line_parent_id",
                table: "categories");

            migrationBuilder.DropIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills");

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                schema: "rental",
                table: "tenants",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "stock_documents",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                schema: "rental",
                table: "service_fees",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                schema: "rental",
                table: "rooms",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "products",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "payment_methods",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "orders",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                schema: "rental",
                table: "leases",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                schema: "rental",
                table: "funds",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "funds",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                schema: "rental",
                table: "fund_entries",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "fund_entries",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "expense_types",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "debt_receipts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "customers",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                table: "categories",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "trash_entry_id",
                schema: "rental",
                table: "bills",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "purged_rows",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    table_name = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    row_id = table.Column<long>(type: "bigint", nullable: false),
                    row_created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_purged_rows", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "purged_rows",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    table_name = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    row_id = table.Column<long>(type: "bigint", nullable: false),
                    row_created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_purged_rows", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "trash_entries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    entity_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    deleted_by_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    purged_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trash_entries", x => x.id);
                    table.CheckConstraint("ck_trash_entries_kind", "kind IN ('INVOICE', 'DRAFT_ORDER', 'CUSTOMER', 'DEBT_RECEIPT', 'FUND_ENTRY', 'STOCK_DOCUMENT', 'PRODUCT', 'CATEGORY', 'FUND', 'PAYMENT_METHOD', 'EXPENSE_TYPE')");
                    table.ForeignKey(
                        name: "fk_trash_entries_deleted_by_id",
                        column: x => x.deleted_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "trash_entries",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<long>(type: "bigint", nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    entity_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    deleted_by_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    purged_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_trash_entries", x => x.id);
                    table.CheckConstraint("ck_rental_trash_entries_kind", "kind IN ('ROOM', 'TENANT', 'BILL', 'FUND_ENTRY', 'FUND', 'SERVICE_FEE')");
                    table.ForeignKey(
                        name: "fk_rental_trash_entries_deleted_by_id",
                        column: x => x.deleted_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_trash_entries_property_id",
                        column: x => x.property_id,
                        principalSchema: "rental",
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Hàng hoá, phòng xoá trước khi có Thùng rác: cũng có 30 ngày, tính từ lúc đã xoá (F54, PF26). Không biết ai xoá nên để trống
            migrationBuilder.Sql("""
                INSERT INTO trash_entries (kind, entity_id, name, deleted_at, created_at, updated_at)
                SELECT 'PRODUCT', id, name, deleted_at, now(), now() FROM products WHERE deleted_at IS NOT NULL ORDER BY id;
                UPDATE products SET trash_entry_id = entry.id, updated_at = now() FROM trash_entries AS entry
                WHERE entry.kind = 'PRODUCT' AND entry.entity_id = products.id;

                INSERT INTO rental.trash_entries (property_id, kind, entity_id, name, deleted_at, created_at, updated_at)
                SELECT property_id, 'ROOM', id, code, deleted_at, now(), now() FROM rental.rooms WHERE deleted_at IS NOT NULL ORDER BY id;
                UPDATE rental.rooms SET trash_entry_id = entry.id, updated_at = now() FROM rental.trash_entries AS entry
                WHERE entry.kind = 'ROOM' AND entry.entity_id = rooms.id;

                -- Xoá phòng là xoá mọi dữ liệu của phòng
                UPDATE rental.leases SET trash_entry_id = room.trash_entry_id, updated_at = now() FROM rental.rooms AS room
                WHERE room.id = leases.room_id AND room.trash_entry_id IS NOT NULL;
                UPDATE rental.bills SET trash_entry_id = lease.trash_entry_id, updated_at = now() FROM rental.leases AS lease
                WHERE lease.id = bills.lease_id AND lease.trash_entry_id IS NOT NULL;
                UPDATE rental.fund_entries SET trash_entry_id = lease.trash_entry_id, updated_at = now() FROM rental.leases AS lease
                WHERE lease.id = fund_entries.lease_id AND lease.trash_entry_id IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "rental",
                table: "rooms");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "products");

            migrationBuilder.CreateIndex(
                name: "ix_rental_tenants_trash_entry_id",
                schema: "rental",
                table: "tenants",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_documents_trash_entry_id",
                table: "stock_documents",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_service_fees_trash_entry_id",
                schema: "rental",
                table: "service_fees",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_rooms_trash_entry_id",
                schema: "rental",
                table: "rooms",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_rooms_code_property_id",
                schema: "rental",
                table: "rooms",
                columns: new[] { "code", "property_id" },
                unique: true,
                filter: "trash_entry_id IS NULL")
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ix_products_trash_entry_id",
                table: "products",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_methods_trash_entry_id",
                table: "payment_methods",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods",
                column: "name",
                unique: true,
                filter: "trash_entry_id IS NULL")
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ix_orders_trash_entry_id",
                table: "orders",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_leases_trash_entry_id",
                schema: "rental",
                table: "leases",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_leases_room_id_active",
                schema: "rental",
                table: "leases",
                column: "room_id",
                unique: true,
                filter: "status = 'ACTIVE' AND trash_entry_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_rental_funds_trash_entry_id",
                schema: "rental",
                table: "funds",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_funds_name_property_id",
                schema: "rental",
                table: "funds",
                columns: new[] { "name", "property_id" },
                unique: true,
                filter: "trash_entry_id IS NULL")
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ix_funds_trash_entry_id",
                table: "funds",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_funds_name_business_line",
                table: "funds",
                columns: new[] { "name", "business_line" },
                unique: true,
                filter: "trash_entry_id IS NULL")
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ix_rental_fund_entries_trash_entry_id",
                schema: "rental",
                table: "fund_entries",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_fund_entries_trash_entry_id",
                table: "fund_entries",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_expense_types_trash_entry_id",
                table: "expense_types",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_expense_types_name",
                table: "expense_types",
                column: "name",
                unique: true,
                filter: "trash_entry_id IS NULL")
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ix_debt_receipts_trash_entry_id",
                table: "debt_receipts",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_customers_trash_entry_id",
                table: "customers",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_categories_trash_entry_id",
                table: "categories",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_categories_name_business_line_parent_id",
                table: "categories",
                columns: new[] { "name", "business_line", "parent_id" },
                unique: true,
                filter: "trash_entry_id IS NULL")
                .Annotation("Npgsql:NullsDistinct", false)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ix_rental_bills_trash_entry_id",
                schema: "rental",
                table: "bills",
                column: "trash_entry_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills",
                columns: new[] { "lease_id", "period" },
                unique: true,
                filter: "status = 'ACTIVE' AND trash_entry_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_purged_rows_table_name_row_id",
                table: "purged_rows",
                columns: new[] { "table_name", "row_id" });

            migrationBuilder.CreateIndex(
                name: "ix_rental_purged_rows_table_name_row_id",
                schema: "rental",
                table: "purged_rows",
                columns: new[] { "table_name", "row_id" });

            migrationBuilder.CreateIndex(
                name: "ix_trash_entries_deleted_at",
                table: "trash_entries",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "ix_trash_entries_deleted_by_id",
                table: "trash_entries",
                column: "deleted_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_trash_entries_deleted_at",
                schema: "rental",
                table: "trash_entries",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "ix_rental_trash_entries_deleted_by_id",
                schema: "rental",
                table: "trash_entries",
                column: "deleted_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_trash_entries_property_id",
                schema: "rental",
                table: "trash_entries",
                column: "property_id");

            migrationBuilder.AddForeignKey(
                name: "fk_rental_bills_trash_entry_id",
                schema: "rental",
                table: "bills",
                column: "trash_entry_id",
                principalSchema: "rental",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_categories_trash_entry_id",
                table: "categories",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_customers_trash_entry_id",
                table: "customers",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_debt_receipts_trash_entry_id",
                table: "debt_receipts",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_expense_types_trash_entry_id",
                table: "expense_types",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_fund_entries_trash_entry_id",
                table: "fund_entries",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_rental_fund_entries_trash_entry_id",
                schema: "rental",
                table: "fund_entries",
                column: "trash_entry_id",
                principalSchema: "rental",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_funds_trash_entry_id",
                table: "funds",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_rental_funds_trash_entry_id",
                schema: "rental",
                table: "funds",
                column: "trash_entry_id",
                principalSchema: "rental",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_rental_leases_trash_entry_id",
                schema: "rental",
                table: "leases",
                column: "trash_entry_id",
                principalSchema: "rental",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_orders_trash_entry_id",
                table: "orders",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payment_methods_trash_entry_id",
                table: "payment_methods",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_trash_entry_id",
                table: "products",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_rental_rooms_trash_entry_id",
                schema: "rental",
                table: "rooms",
                column: "trash_entry_id",
                principalSchema: "rental",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_rental_service_fees_trash_entry_id",
                schema: "rental",
                table: "service_fees",
                column: "trash_entry_id",
                principalSchema: "rental",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_documents_trash_entry_id",
                table: "stock_documents",
                column: "trash_entry_id",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_rental_tenants_trash_entry_id",
                schema: "rental",
                table: "tenants",
                column: "trash_entry_id",
                principalSchema: "rental",
                principalTable: "trash_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rental_bills_trash_entry_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropForeignKey(
                name: "fk_categories_trash_entry_id",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "fk_customers_trash_entry_id",
                table: "customers");

            migrationBuilder.DropForeignKey(
                name: "fk_debt_receipts_trash_entry_id",
                table: "debt_receipts");

            migrationBuilder.DropForeignKey(
                name: "fk_expense_types_trash_entry_id",
                table: "expense_types");

            migrationBuilder.DropForeignKey(
                name: "fk_fund_entries_trash_entry_id",
                table: "fund_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_rental_fund_entries_trash_entry_id",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_funds_trash_entry_id",
                table: "funds");

            migrationBuilder.DropForeignKey(
                name: "fk_rental_funds_trash_entry_id",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropForeignKey(
                name: "fk_rental_leases_trash_entry_id",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropForeignKey(
                name: "fk_orders_trash_entry_id",
                table: "orders");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_methods_trash_entry_id",
                table: "payment_methods");

            migrationBuilder.DropForeignKey(
                name: "fk_products_trash_entry_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_rental_rooms_trash_entry_id",
                schema: "rental",
                table: "rooms");

            migrationBuilder.DropForeignKey(
                name: "fk_rental_service_fees_trash_entry_id",
                schema: "rental",
                table: "service_fees");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_documents_trash_entry_id",
                table: "stock_documents");

            migrationBuilder.DropForeignKey(
                name: "fk_rental_tenants_trash_entry_id",
                schema: "rental",
                table: "tenants");

            migrationBuilder.DropTable(
                name: "purged_rows");

            migrationBuilder.DropTable(
                name: "purged_rows",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "trash_entries");

            migrationBuilder.DropTable(
                name: "trash_entries",
                schema: "rental");

            migrationBuilder.DropIndex(
                name: "ix_rental_tenants_trash_entry_id",
                schema: "rental",
                table: "tenants");

            migrationBuilder.DropIndex(
                name: "ix_stock_documents_trash_entry_id",
                table: "stock_documents");

            migrationBuilder.DropIndex(
                name: "ix_rental_service_fees_trash_entry_id",
                schema: "rental",
                table: "service_fees");

            migrationBuilder.DropIndex(
                name: "ix_rental_rooms_trash_entry_id",
                schema: "rental",
                table: "rooms");

            migrationBuilder.DropIndex(
                name: "ux_rental_rooms_code_property_id",
                schema: "rental",
                table: "rooms");

            migrationBuilder.DropIndex(
                name: "ix_products_trash_entry_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_payment_methods_trash_entry_id",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "ix_orders_trash_entry_id",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "ix_rental_leases_trash_entry_id",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropIndex(
                name: "ux_rental_leases_room_id_active",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropIndex(
                name: "ix_rental_funds_trash_entry_id",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropIndex(
                name: "ux_rental_funds_name_property_id",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropIndex(
                name: "ix_funds_trash_entry_id",
                table: "funds");

            migrationBuilder.DropIndex(
                name: "ux_funds_name_business_line",
                table: "funds");

            migrationBuilder.DropIndex(
                name: "ix_rental_fund_entries_trash_entry_id",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ix_fund_entries_trash_entry_id",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ix_expense_types_trash_entry_id",
                table: "expense_types");

            migrationBuilder.DropIndex(
                name: "ux_expense_types_name",
                table: "expense_types");

            migrationBuilder.DropIndex(
                name: "ix_debt_receipts_trash_entry_id",
                table: "debt_receipts");

            migrationBuilder.DropIndex(
                name: "ix_customers_trash_entry_id",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "ix_categories_trash_entry_id",
                table: "categories");

            migrationBuilder.DropIndex(
                name: "ux_categories_name_business_line_parent_id",
                table: "categories");

            migrationBuilder.DropIndex(
                name: "ix_rental_bills_trash_entry_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                schema: "rental",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "stock_documents");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                schema: "rental",
                table: "service_fees");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                schema: "rental",
                table: "rooms");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "products");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "funds");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "fund_entries");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "expense_types");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "debt_receipts");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "trash_entry_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "rental",
                table: "rooms",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "products",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_rental_rooms_code_property_id",
                schema: "rental",
                table: "rooms",
                columns: new[] { "code", "property_id" },
                unique: true,
                filter: "deleted_at IS NULL")
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods",
                column: "name",
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ux_rental_leases_room_id_active",
                schema: "rental",
                table: "leases",
                column: "room_id",
                unique: true,
                filter: "status = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "ux_rental_funds_name_property_id",
                schema: "rental",
                table: "funds",
                columns: new[] { "name", "property_id" },
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ux_funds_name_business_line",
                table: "funds",
                columns: new[] { "name", "business_line" },
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ux_expense_types_name",
                table: "expense_types",
                column: "name",
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ux_categories_name_business_line_parent_id",
                table: "categories",
                columns: new[] { "name", "business_line", "parent_id" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills",
                columns: new[] { "lease_id", "period" },
                unique: true,
                filter: "status = 'ACTIVE'");

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_order_id",
                table: "stock_movements",
                column: "order_id",
                principalTable: "orders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_stock_document_id",
                table: "stock_movements",
                column: "stock_document_id",
                principalTable: "stock_documents",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
