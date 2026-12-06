using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashMethodFundCheckAndDraftsIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_methods_cash_has_fund",
                table: "payment_methods",
                sql: "kind <> 'CASH' OR default_fund_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_orders_drafts_created_at",
                table: "orders",
                columns: new[] { "created_at", "id" },
                filter: "status = 'DRAFT'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_methods_cash_has_fund",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "ix_orders_drafts_created_at",
                table: "orders");
        }
    }
}
