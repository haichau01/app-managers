using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPriceChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_products_sale_price",
                table: "products");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_discount_within_sale_price",
                table: "products",
                sql: "discount_amount IS NULL OR discount_amount <= sale_price");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_price_at_sale_without_discount",
                table: "products",
                sql: "NOT requires_price_at_sale OR discount_type IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_sale_price",
                table: "products",
                sql: "sale_price BETWEEN 0 AND 999999999");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_products_discount_within_sale_price",
                table: "products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_price_at_sale_without_discount",
                table: "products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_sale_price",
                table: "products");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_sale_price",
                table: "products",
                sql: "sale_price >= 0");
        }
    }
}
