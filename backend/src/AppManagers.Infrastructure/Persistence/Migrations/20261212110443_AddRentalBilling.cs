using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalBilling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_meter_readings_kind",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.AddColumn<decimal>(
                name: "electricity_new_meter_start",
                schema: "rental",
                table: "meter_readings",
                type: "numeric(8,1)",
                precision: 8,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "electricity_old_meter_final",
                schema: "rental",
                table: "meter_readings",
                type: "numeric(8,1)",
                precision: 8,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "period",
                schema: "rental",
                table: "meter_readings",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "water_new_meter_start",
                schema: "rental",
                table: "meter_readings",
                type: "numeric(8,1)",
                precision: 8,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "water_old_meter_final",
                schema: "rental",
                table: "meter_readings",
                type: "numeric(8,1)",
                precision: 8,
                scale: 1,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "bills",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    lease_id = table.Column<long>(type: "bigint", nullable: false),
                    period = table.Column<DateOnly>(type: "date", nullable: false),
                    meter_reading_id = table.Column<long>(type: "bigint", nullable: false),
                    total_amount = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cancel_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cancelled_by_id = table.Column<long>(type: "bigint", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_bills", x => x.id);
                    table.CheckConstraint("ck_rental_bills_cancellation", "(status = 'CANCELLED' AND cancel_reason IS NOT NULL AND cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL) OR (status = 'ACTIVE' AND cancel_reason IS NULL AND cancelled_by_id IS NULL AND cancelled_at IS NULL)");
                    table.CheckConstraint("ck_rental_bills_period", "extract(day FROM period) = 1");
                    table.CheckConstraint("ck_rental_bills_status", "status IN ('ACTIVE', 'CANCELLED')");
                    table.CheckConstraint("ck_rental_bills_total_amount", "total_amount >= 0");
                    table.ForeignKey(
                        name: "fk_rental_bills_cancelled_by_id",
                        column: x => x.cancelled_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_bills_created_by_id",
                        column: x => x.created_by_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_bills_lease_id",
                        column: x => x.lease_id,
                        principalSchema: "rental",
                        principalTable: "leases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_bills_meter_reading_id",
                        column: x => x.meter_reading_id,
                        principalSchema: "rental",
                        principalTable: "meter_readings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bill_lines",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    bill_id = table.Column<long>(type: "bigint", nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(9,1)", precision: 9, scale: 1, nullable: true),
                    unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    unit_price = table.Column<long>(type: "bigint", nullable: true),
                    line_amount = table.Column<long>(type: "bigint", nullable: false),
                    previous_reading = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: true),
                    current_reading = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: true),
                    old_meter_final = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: true),
                    new_meter_start = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_bill_lines", x => x.id);
                    table.CheckConstraint("ck_rental_bill_lines_adjustments_have_no_quantity", "(kind IN ('ADDITION', 'DEDUCTION')) = (quantity IS NULL AND unit IS NULL AND unit_price IS NULL)");
                    table.CheckConstraint("ck_rental_bill_lines_kind", "kind IN ('RENT', 'ELECTRICITY', 'WATER', 'SERVICE', 'ADDITION', 'DEDUCTION')");
                    table.CheckConstraint("ck_rental_bill_lines_line_amount", "line_amount >= 0");
                    table.CheckConstraint("ck_rental_bill_lines_unit", "unit IN ('DAY', 'KILOWATT_HOUR', 'CUBIC_METER', 'PERSON', 'VEHICLE', 'ROOM')");
                    table.ForeignKey(
                        name: "fk_rental_bill_lines_bill_id",
                        column: x => x.bill_id,
                        principalSchema: "rental",
                        principalTable: "bills",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_rental_meter_readings_lease_id_period",
                schema: "rental",
                table: "meter_readings",
                columns: new[] { "lease_id", "period" },
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "ix_rental_bill_lines_bill_id",
                schema: "rental",
                table: "bill_lines",
                column: "bill_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_bills_cancelled_by_id",
                schema: "rental",
                table: "bills",
                column: "cancelled_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_bills_created_by_id",
                schema: "rental",
                table: "bills",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_bills_lease_id",
                schema: "rental",
                table: "bills",
                column: "lease_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_bills_meter_reading_id",
                schema: "rental",
                table: "bills",
                column: "meter_reading_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_bills_period",
                schema: "rental",
                table: "bills",
                column: "period");

            migrationBuilder.CreateIndex(
                name: "ux_rental_bills_code",
                schema: "rental",
                table: "bills",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rental_bills_lease_id_period_active",
                schema: "rental",
                table: "bills",
                columns: new[] { "lease_id", "period" },
                unique: true,
                filter: "status = 'ACTIVE'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bill_lines",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "bills",
                schema: "rental");

            migrationBuilder.DropIndex(
                name: "ux_rental_meter_readings_lease_id_period",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_meter_readings_kind",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rental_meter_readings_period",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "electricity_new_meter_start",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "electricity_old_meter_final",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "period",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "water_new_meter_start",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.DropColumn(
                name: "water_old_meter_final",
                schema: "rental",
                table: "meter_readings");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_meter_readings_kind",
                schema: "rental",
                table: "meter_readings",
                sql: "kind IN ('MOVE_IN')");
        }
    }
}
