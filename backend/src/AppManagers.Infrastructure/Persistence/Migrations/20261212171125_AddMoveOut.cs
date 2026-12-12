using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMoveOut : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_meter_readings_kind",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_meter_readings_period",
                schema: "rental",
                table: "meter_readings");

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

            migrationBuilder.AddColumn<DateOnly>(
                name: "move_out_date",
                schema: "rental",
                table: "leases",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "move_out_key",
                schema: "rental",
                table: "leases",
                type: "character varying(36)",
                maxLength: 36,
                nullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "fund_entry_id",
                schema: "rental",
                table: "bill_allocations",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<long>(
                name: "deposit_deduction_id",
                schema: "rental",
                table: "bill_allocations",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "deposit_deductions",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lease_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_deposit_deductions", x => x.id);
                    table.CheckConstraint("ck_rental_deposit_deductions_amount", "amount > 0");
                    table.CheckConstraint("ck_rental_deposit_deductions_status", "status IN ('ACTIVE', 'CANCELLED')");
                    table.ForeignKey(
                        name: "fk_rental_deposit_deductions_lease_id",
                        column: x => x.lease_id,
                        principalSchema: "rental",
                        principalTable: "leases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_meter_readings_kind",
                schema: "rental",
                table: "meter_readings",
                sql: "kind IN ('MOVE_IN', 'PERIODIC', 'MOVE_OUT')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_meter_readings_period",
                schema: "rental",
                table: "meter_readings",
                sql: "(kind = 'PERIODIC' AND period IS NOT NULL AND extract(day FROM period) = 1) OR (kind IN ('MOVE_IN', 'MOVE_OUT') AND period IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_leases_move_out",
                schema: "rental",
                table: "leases",
                sql: "(status = 'ENDED') = (move_out_date IS NOT NULL) AND (move_out_date IS NULL OR move_out_date >= start_date)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind IN ('EXPENSE', 'DEPOSIT_OUT') AND direction = 'OUT') OR (kind IN ('OTHER_IN', 'DEPOSIT_IN', 'RENT_IN') AND direction = 'IN') OR kind = 'FUND_TRANSFER'");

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

            migrationBuilder.CreateIndex(
                name: "ux_rental_bill_allocations_deposit_deduction_id_bill_id",
                schema: "rental",
                table: "bill_allocations",
                columns: new[] { "deposit_deduction_id", "bill_id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_bill_allocations_source",
                schema: "rental",
                table: "bill_allocations",
                sql: "(fund_entry_id IS NULL) <> (deposit_deduction_id IS NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_rental_deposit_deductions_lease_id",
                schema: "rental",
                table: "deposit_deductions",
                column: "lease_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_deposit_deductions_lease_id_active",
                schema: "rental",
                table: "deposit_deductions",
                column: "lease_id",
                unique: true,
                filter: "status = 'ACTIVE'");

            migrationBuilder.AddForeignKey(
                name: "fk_rental_bill_allocations_deposit_deduction_id",
                schema: "rental",
                table: "bill_allocations",
                column: "deposit_deduction_id",
                principalSchema: "rental",
                principalTable: "deposit_deductions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rental_bill_allocations_deposit_deduction_id",
                schema: "rental",
                table: "bill_allocations");

            migrationBuilder.DropTable(
                name: "deposit_deductions",
                schema: "rental");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_meter_readings_kind",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_meter_readings_period",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_leases_move_out",
                schema: "rental",
                table: "leases");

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

            migrationBuilder.DropIndex(
                name: "ux_rental_bill_allocations_deposit_deduction_id_bill_id",
                schema: "rental",
                table: "bill_allocations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_bill_allocations_source",
                schema: "rental",
                table: "bill_allocations");

            migrationBuilder.DropColumn(
                name: "move_out_date",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropColumn(
                name: "move_out_key",
                schema: "rental",
                table: "leases");

            migrationBuilder.DropColumn(
                name: "deposit_deduction_id",
                schema: "rental",
                table: "bill_allocations");

            migrationBuilder.AlterColumn<long>(
                name: "fund_entry_id",
                schema: "rental",
                table: "bill_allocations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_meter_readings_kind",
                schema: "rental",
                table: "meter_readings",
                sql: "kind IN ('MOVE_IN', 'PERIODIC')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_meter_readings_period",
                schema: "rental",
                table: "meter_readings",
                sql: "(kind = 'PERIODIC' AND period IS NOT NULL AND extract(day FROM period) = 1) OR (kind = 'MOVE_IN' AND period IS NULL)");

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
        }
    }
}
