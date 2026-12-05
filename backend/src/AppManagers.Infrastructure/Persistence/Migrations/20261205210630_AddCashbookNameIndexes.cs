using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashbookNameIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods");

            migrationBuilder.CreateIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods",
                column: "name",
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ux_funds_name_business_line",
                table: "funds",
                columns: new[] { "name", "business_line" },
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "ux_funds_name_business_line",
                table: "funds");

            migrationBuilder.CreateIndex(
                name: "ux_payment_methods_name",
                table: "payment_methods",
                column: "name",
                unique: true);
        }
    }
}
