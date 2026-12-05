using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CaseInsensitiveCategoryNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_categories_business_line_parent_id_name",
                table: "categories");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:CollationDefinition:case_insensitive", "und-u-ks-level2,und-u-ks-level2,icu,False");

            migrationBuilder.CreateIndex(
                name: "ux_categories_name_business_line_parent_id",
                table: "categories",
                columns: new[] { "name", "business_line", "parent_id" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_categories_name_business_line_parent_id",
                table: "categories");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:CollationDefinition:case_insensitive", "und-u-ks-level2,und-u-ks-level2,icu,False");

            migrationBuilder.CreateIndex(
                name: "ux_categories_business_line_parent_id_name",
                table: "categories",
                columns: new[] { "business_line", "parent_id", "name" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }
    }
}
