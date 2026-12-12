using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBillAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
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

            migrationBuilder.CreateTable(
                name: "bill_allocations",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fund_entry_id = table.Column<long>(type: "bigint", nullable: false),
                    bill_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_bill_allocations", x => x.id);
                    table.CheckConstraint("ck_rental_bill_allocations_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_rental_bill_allocations_bill_id",
                        column: x => x.bill_id,
                        principalSchema: "rental",
                        principalTable: "bills",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_bill_allocations_fund_entry_id",
                        column: x => x.fund_entry_id,
                        principalSchema: "rental",
                        principalTable: "fund_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind = 'EXPENSE' AND direction = 'OUT') OR (kind IN ('OTHER_IN', 'DEPOSIT_IN', 'RENT_IN') AND direction = 'IN') OR kind = 'FUND_TRANSFER'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "kind IN ('EXPENSE', 'OTHER_IN', 'FUND_TRANSFER', 'DEPOSIT_IN', 'RENT_IN')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_lease_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind IN ('DEPOSIT_IN', 'RENT_IN')) = (lease_id IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_rental_bill_allocations_bill_id",
                schema: "rental",
                table: "bill_allocations",
                column: "bill_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_bill_allocations_fund_entry_id_bill_id",
                schema: "rental",
                table: "bill_allocations",
                columns: new[] { "fund_entry_id", "bill_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bill_allocations",
                schema: "rental");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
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

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind = 'EXPENSE' AND direction = 'OUT') OR (kind IN ('OTHER_IN', 'DEPOSIT_IN') AND direction = 'IN') OR kind = 'FUND_TRANSFER'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "kind IN ('EXPENSE', 'OTHER_IN', 'FUND_TRANSFER', 'DEPOSIT_IN')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_lease_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind = 'DEPOSIT_IN') = (lease_id IS NOT NULL)");
        }
    }
}
