using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPropertyTrash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "rental",
                table: "properties",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "deleted_by_id",
                schema: "rental",
                table: "properties",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_rental_properties_deleted_by_id",
                schema: "rental",
                table: "properties",
                column: "deleted_by_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_properties_deletion",
                schema: "rental",
                table: "properties",
                sql: "(deleted_at IS NULL) = (deleted_by_id IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "fk_rental_properties_deleted_by_id",
                schema: "rental",
                table: "properties",
                column: "deleted_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rental_properties_deleted_by_id",
                schema: "rental",
                table: "properties");

            migrationBuilder.DropIndex(
                name: "ix_rental_properties_deleted_by_id",
                schema: "rental",
                table: "properties");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_properties_deletion",
                schema: "rental",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "rental",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "deleted_by_id",
                schema: "rental",
                table: "properties");
        }
    }
}
