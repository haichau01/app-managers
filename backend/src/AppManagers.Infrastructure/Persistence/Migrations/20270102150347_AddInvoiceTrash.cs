using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceTrash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "deleted_by_id",
                table: "orders",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "rental",
                table: "fund_entries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "fund_entries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "debt_receipts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "rental",
                table: "bills",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "deleted_by_id",
                schema: "rental",
                table: "bills",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_orders_deleted_by_id",
                table: "orders",
                column: "deleted_by_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_orders_deletion",
                table: "orders",
                sql: "(deleted_at IS NULL) = (deleted_by_id IS NULL) AND (deleted_at IS NULL OR invoice_code IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_rental_bills_deleted_by_id",
                schema: "rental",
                table: "bills",
                column: "deleted_by_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills",
                columns: new[] { "lease_id", "period" },
                unique: true,
                filter: "status = 'ACTIVE' AND deleted_at IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_bills_deletion",
                schema: "rental",
                table: "bills",
                sql: "(deleted_at IS NULL) = (deleted_by_id IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "fk_rental_bills_deleted_by_id",
                schema: "rental",
                table: "bills",
                column: "deleted_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_orders_deleted_by_id",
                table: "orders",
                column: "deleted_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rental_bills_deleted_by_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropForeignKey(
                name: "fk_orders_deleted_by_id",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "ix_orders_deleted_by_id",
                table: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_orders_deletion",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "ix_rental_bills_deleted_by_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_bills_deletion",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "deleted_by_id",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "fund_entries");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "debt_receipts");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "deleted_by_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.CreateIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills",
                columns: new[] { "lease_id", "period" },
                unique: true,
                filter: "status = 'ACTIVE'");
        }
    }
}
