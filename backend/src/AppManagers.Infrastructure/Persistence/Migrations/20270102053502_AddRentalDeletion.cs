using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rental_audit_logs_property_id",
                schema: "rental",
                table: "audit_logs");

            migrationBuilder.DropIndex(
                name: "ux_rental_rooms_code_property_id",
                schema: "rental",
                table: "rooms");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "rental",
                table: "rooms",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "rental",
                table: "properties",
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_rental_rooms_code_property_id",
                schema: "rental",
                table: "rooms");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "rental",
                table: "rooms");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "rental",
                table: "properties");

            migrationBuilder.CreateIndex(
                name: "ux_rental_rooms_code_property_id",
                schema: "rental",
                table: "rooms",
                columns: new[] { "code", "property_id" },
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.AddForeignKey(
                name: "fk_rental_audit_logs_property_id",
                schema: "rental",
                table: "audit_logs",
                column: "property_id",
                principalSchema: "rental",
                principalTable: "properties",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
