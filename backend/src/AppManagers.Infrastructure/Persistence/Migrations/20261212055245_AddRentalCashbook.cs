using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalCashbook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "account_number",
                schema: "rental",
                table: "funds",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "bank_name",
                schema: "rental",
                table: "funds",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            // Quỹ đã có đều là quỹ tiền mặt, luôn đang dùng
            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                schema: "rental",
                table: "funds",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "fund_entries",
                schema: "rental",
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
                    idempotency_key = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true),
                    counterpart_entry_id = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("pk_rental_fund_entries", x => x.id);
                    table.CheckConstraint("ck_rental_fund_entries_amount", "amount > 0");
                    table.CheckConstraint("ck_rental_fund_entries_cancellation", "(status = 'CANCELLED' AND cancel_reason IS NOT NULL AND cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL) OR (status = 'ACTIVE' AND cancel_reason IS NULL AND cancelled_by_id IS NULL AND cancelled_at IS NULL)");
                    table.CheckConstraint("ck_rental_fund_entries_counterpart", "counterpart_entry_id IS NULL OR kind = 'FUND_TRANSFER'");
                    table.CheckConstraint("ck_rental_fund_entries_direction", "direction IN ('IN', 'OUT')");
                    table.CheckConstraint("ck_rental_fund_entries_direction_matches_kind", "(kind = 'EXPENSE' AND direction = 'OUT') OR (kind = 'OTHER_IN' AND direction = 'IN') OR kind = 'FUND_TRANSFER'");
                    table.CheckConstraint("ck_rental_fund_entries_idempotency_key", "idempotency_key IS NOT NULL OR (kind = 'FUND_TRANSFER' AND direction = 'IN')");
                    table.CheckConstraint("ck_rental_fund_entries_kind", "kind IN ('EXPENSE', 'OTHER_IN', 'FUND_TRANSFER')");
                    table.CheckConstraint("ck_rental_fund_entries_status", "status IN ('ACTIVE', 'CANCELLED')");
                    table.ForeignKey(
                        name: "fk_rental_fund_entries_cancelled_by_id",
                        column: x => x.cancelled_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_fund_entries_counterpart_entry_id",
                        column: x => x.counterpart_entry_id,
                        principalSchema: "rental",
                        principalTable: "fund_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_fund_entries_created_by_id",
                        column: x => x.created_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_fund_entries_fund_id",
                        column: x => x.fund_id,
                        principalSchema: "rental",
                        principalTable: "funds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_rental_funds_name_property_id",
                schema: "rental",
                table: "funds",
                columns: new[] { "name", "property_id" },
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_funds_cash_always_active",
                schema: "rental",
                table: "funds",
                sql: "kind <> 'CASH' OR is_active");

            migrationBuilder.CreateIndex(
                name: "ix_rental_fund_entries_cancelled_by_id",
                schema: "rental",
                table: "fund_entries",
                column: "cancelled_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_fund_entries_created_by_id",
                schema: "rental",
                table: "fund_entries",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_fund_entries_fund_id_occurred_at",
                schema: "rental",
                table: "fund_entries",
                columns: new[] { "fund_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ux_rental_fund_entries_code_direction",
                schema: "rental",
                table: "fund_entries",
                columns: new[] { "code", "direction" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rental_fund_entries_counterpart_entry_id",
                schema: "rental",
                table: "fund_entries",
                column: "counterpart_entry_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rental_fund_entries_idempotency_key",
                schema: "rental",
                table: "fund_entries",
                column: "idempotency_key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fund_entries",
                schema: "rental");

            migrationBuilder.DropIndex(
                name: "ux_rental_funds_name_property_id",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_funds_cash_always_active",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropColumn(
                name: "account_number",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropColumn(
                name: "bank_name",
                schema: "rental",
                table: "funds");

            migrationBuilder.DropColumn(
                name: "is_active",
                schema: "rental",
                table: "funds");
        }
    }
}
