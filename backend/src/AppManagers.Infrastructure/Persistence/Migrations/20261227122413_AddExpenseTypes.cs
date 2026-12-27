using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "expense_type_id",
                table: "fund_entries",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "expense_types",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_expense_types", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_fund_entries_expense_type_id",
                table: "fund_entries",
                column: "expense_type_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_fund_entries_expense_type_only_for_manual_payment",
                table: "fund_entries",
                sql: "expense_type_id IS NULL OR kind = 'OTHER_OUT'");

            migrationBuilder.CreateIndex(
                name: "ux_expense_types_name",
                table: "expense_types",
                column: "name",
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.AddForeignKey(
                name: "fk_fund_entries_expense_type_id",
                table: "fund_entries",
                column: "expense_type_id",
                principalTable: "expense_types",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_fund_entries_expense_type_id",
                table: "fund_entries");

            migrationBuilder.DropTable(
                name: "expense_types");

            migrationBuilder.DropIndex(
                name: "ix_fund_entries_expense_type_id",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_fund_entries_expense_type_only_for_manual_payment",
                table: "fund_entries");

            migrationBuilder.DropColumn(
                name: "expense_type_id",
                table: "fund_entries");
        }
    }
}
