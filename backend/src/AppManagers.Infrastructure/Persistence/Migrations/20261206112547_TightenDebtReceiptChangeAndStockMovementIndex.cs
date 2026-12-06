using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TightenDebtReceiptChangeAndStockMovementIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_stock_movements_product_id",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_debt_receipts_change",
                table: "debt_receipts");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_product_id_id",
                table: "stock_movements",
                columns: new[] { "product_id", "id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_debt_receipts_change",
                table: "debt_receipts",
                sql: "change_amount <= cash_received AND (cash_received = 0 OR amount = cash_received - change_amount)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_stock_movements_product_id_id",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_debt_receipts_change",
                table: "debt_receipts");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_product_id",
                table: "stock_movements",
                column: "product_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_debt_receipts_change",
                table: "debt_receipts",
                sql: "change_amount <= cash_received AND (change_amount = 0 OR amount = cash_received - change_amount)");
        }
    }
}
