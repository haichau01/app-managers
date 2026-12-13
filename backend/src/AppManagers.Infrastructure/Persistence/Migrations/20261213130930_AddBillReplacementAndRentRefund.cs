using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBillReplacementAndRentRefund : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_leases_status",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_idempotency_key",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_kind",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_lease_matches_kind",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.AddColumn<long>(
                name: "replaced_bill_id",
                schema: "rental",
                table: "bills",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_leases_status",
                schema: "rental",
                table: "leases",
                sql: "status IN ('ACTIVE', 'ENDED', 'CANCELLED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind IN ('EXPENSE', 'DEPOSIT_OUT', 'RENT_OUT') AND direction = 'OUT') OR (kind IN ('OTHER_IN', 'DEPOSIT_IN', 'RENT_IN') AND direction = 'IN') OR kind = 'FUND_TRANSFER'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_idempotency_key",
                schema: "rental",
                table: "fund_entries",
                sql: "idempotency_key IS NOT NULL OR (kind = 'FUND_TRANSFER' AND direction = 'IN') OR kind = 'RENT_OUT'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "kind IN ('EXPENSE', 'OTHER_IN', 'FUND_TRANSFER', 'DEPOSIT_IN', 'RENT_IN', 'DEPOSIT_OUT', 'RENT_OUT')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_lease_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind IN ('DEPOSIT_IN', 'DEPOSIT_OUT', 'RENT_IN', 'RENT_OUT')) = (lease_id IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ux_rental_bills_replaced_bill_id",
                schema: "rental",
                table: "bills",
                column: "replaced_bill_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_rental_bills_replaced_bill_id",
                schema: "rental",
                table: "bills",
                column: "replaced_bill_id",
                principalSchema: "rental",
                principalTable: "bills",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rental_bills_replaced_bill_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_leases_status",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_idempotency_key",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_kind",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_lease_matches_kind",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ux_rental_bills_replaced_bill_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "replaced_bill_id",
                schema: "rental",
                table: "bills");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_leases_status",
                schema: "rental",
                table: "leases",
                sql: "status IN ('ACTIVE', 'ENDED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind IN ('EXPENSE', 'DEPOSIT_OUT') AND direction = 'OUT') OR (kind IN ('OTHER_IN', 'DEPOSIT_IN', 'RENT_IN') AND direction = 'IN') OR kind = 'FUND_TRANSFER'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_idempotency_key",
                schema: "rental",
                table: "fund_entries",
                sql: "idempotency_key IS NOT NULL OR (kind = 'FUND_TRANSFER' AND direction = 'IN')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "kind IN ('EXPENSE', 'OTHER_IN', 'FUND_TRANSFER', 'DEPOSIT_IN', 'RENT_IN', 'DEPOSIT_OUT')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_lease_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind IN ('DEPOSIT_IN', 'DEPOSIT_OUT', 'RENT_IN')) = (lease_id IS NOT NULL)");
        }
    }
}
