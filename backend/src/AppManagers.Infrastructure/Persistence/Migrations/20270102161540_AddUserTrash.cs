using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTrash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_users_username",
                table: "users");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "deleted_by_id",
                table: "users",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_deleted_by_id",
                table: "users",
                column: "deleted_by_id");

            migrationBuilder.CreateIndex(
                name: "ux_users_username",
                table: "users",
                column: "username",
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_deletion",
                table: "users",
                sql: "(deleted_at IS NULL) = (deleted_by_id IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "fk_users_deleted_by_id",
                table: "users",
                column: "deleted_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_users_deleted_by_id",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_users_deleted_by_id",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ux_users_username",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_deletion",
                table: "users");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "users");

            migrationBuilder.DropColumn(
                name: "deleted_by_id",
                table: "users");

            migrationBuilder.CreateIndex(
                name: "ux_users_username",
                table: "users",
                column: "username",
                unique: true);
        }
    }
}
