using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TightenBillLineQuantityCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_bill_lines_adjustments_have_no_quantity",
                schema: "rental",
                table: "bill_lines");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_bill_lines_adjustments_have_no_quantity",
                schema: "rental",
                table: "bill_lines",
                sql: "(kind IN ('ADDITION', 'DEDUCTION') AND num_nonnulls(quantity, unit, unit_price) = 0) OR (kind NOT IN ('ADDITION', 'DEDUCTION') AND num_nonnulls(quantity, unit, unit_price) = 3)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_bill_lines_adjustments_have_no_quantity",
                schema: "rental",
                table: "bill_lines");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_bill_lines_adjustments_have_no_quantity",
                schema: "rental",
                table: "bill_lines",
                sql: "(kind IN ('ADDITION', 'DEDUCTION')) = (quantity IS NULL AND unit IS NULL AND unit_price IS NULL)");
        }
    }
}
