using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalLeasing : Migration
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

            migrationBuilder.AddColumn<long>(
                name: "lease_id",
                schema: "rental",
                table: "fund_entries",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "tenants",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<long>(type: "bigint", nullable: false),
                    full_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: true),
                    id_number = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_tenants", x => x.id);
                    table.ForeignKey(
                        name: "fk_rental_tenants_property_id",
                        column: x => x.property_id,
                        principalSchema: "rental",
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "leases",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    room_id = table.Column<long>(type: "bigint", nullable: false),
                    main_tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    rent = table.Column<long>(type: "bigint", nullable: false),
                    deposit_amount = table.Column<long>(type: "bigint", nullable: false),
                    occupant_count = table.Column<int>(type: "integer", nullable: false),
                    vehicle_count = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    idempotency_key = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_leases", x => x.id);
                    table.CheckConstraint("ck_rental_leases_amounts", "rent BETWEEN 0 AND 999999999 AND deposit_amount BETWEEN 0 AND 999999999");
                    table.CheckConstraint("ck_rental_leases_counts", "occupant_count BETWEEN 1 AND 99 AND vehicle_count BETWEEN 0 AND 99");
                    table.CheckConstraint("ck_rental_leases_dates", "end_date IS NULL OR end_date >= start_date");
                    table.CheckConstraint("ck_rental_leases_status", "status IN ('ACTIVE', 'ENDED')");
                    table.ForeignKey(
                        name: "fk_rental_leases_main_tenant_id",
                        column: x => x.main_tenant_id,
                        principalSchema: "rental",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_leases_room_id",
                        column: x => x.room_id,
                        principalSchema: "rental",
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_documents",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    side = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false),
                    content_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_tenant_documents", x => x.id);
                    table.CheckConstraint("ck_rental_tenant_documents_content_size", "octet_length(content) BETWEEN 1 AND 2097152");
                    table.CheckConstraint("ck_rental_tenant_documents_content_type", "content_type IN ('image/jpeg', 'image/png', 'image/webp')");
                    table.CheckConstraint("ck_rental_tenant_documents_side", "side IN ('FRONT', 'BACK')");
                    table.ForeignKey(
                        name: "fk_rental_tenant_documents_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "rental",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lease_occupants",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lease_id = table.Column<long>(type: "bigint", nullable: false),
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_lease_occupants", x => x.id);
                    table.ForeignKey(
                        name: "fk_rental_lease_occupants_lease_id",
                        column: x => x.lease_id,
                        principalSchema: "rental",
                        principalTable: "leases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_lease_occupants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "rental",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lease_service_fees",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lease_id = table.Column<long>(type: "bigint", nullable: false),
                    service_fee_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_lease_service_fees", x => x.id);
                    table.ForeignKey(
                        name: "fk_rental_lease_service_fees_lease_id",
                        column: x => x.lease_id,
                        principalSchema: "rental",
                        principalTable: "leases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_lease_service_fees_service_fee_id",
                        column: x => x.service_fee_id,
                        principalSchema: "rental",
                        principalTable: "service_fees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "meter_readings",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    room_id = table.Column<long>(type: "bigint", nullable: false),
                    lease_id = table.Column<long>(type: "bigint", nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    read_on = table.Column<DateOnly>(type: "date", nullable: false),
                    electricity_reading = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: false),
                    water_reading = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_meter_readings", x => x.id);
                    table.CheckConstraint("ck_rental_meter_readings_kind", "kind IN ('MOVE_IN')");
                    table.CheckConstraint("ck_rental_meter_readings_not_negative", "electricity_reading >= 0 AND (water_reading IS NULL OR water_reading >= 0)");
                    table.ForeignKey(
                        name: "fk_rental_meter_readings_lease_id",
                        column: x => x.lease_id,
                        principalSchema: "rental",
                        principalTable: "leases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_meter_readings_room_id",
                        column: x => x.room_id,
                        principalSchema: "rental",
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_rental_fund_entries_lease_id",
                schema: "rental",
                table: "fund_entries",
                column: "lease_id");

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

            migrationBuilder.CreateIndex(
                name: "ix_rental_lease_occupants_tenant_id",
                schema: "rental",
                table: "lease_occupants",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_lease_occupants_lease_id_tenant_id",
                schema: "rental",
                table: "lease_occupants",
                columns: new[] { "lease_id", "tenant_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rental_lease_service_fees_service_fee_id",
                schema: "rental",
                table: "lease_service_fees",
                column: "service_fee_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_lease_service_fees_lease_id_service_fee_id",
                schema: "rental",
                table: "lease_service_fees",
                columns: new[] { "lease_id", "service_fee_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rental_leases_main_tenant_id",
                schema: "rental",
                table: "leases",
                column: "main_tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_leases_room_id",
                schema: "rental",
                table: "leases",
                column: "room_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_leases_idempotency_key",
                schema: "rental",
                table: "leases",
                column: "idempotency_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rental_leases_room_id_active",
                schema: "rental",
                table: "leases",
                column: "room_id",
                unique: true,
                filter: "status = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "ix_rental_meter_readings_lease_id",
                schema: "rental",
                table: "meter_readings",
                column: "lease_id");

            migrationBuilder.CreateIndex(
                name: "ix_rental_meter_readings_room_id",
                schema: "rental",
                table: "meter_readings",
                column: "room_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_meter_readings_lease_id_move_in",
                schema: "rental",
                table: "meter_readings",
                column: "lease_id",
                unique: true,
                filter: "kind = 'MOVE_IN'");

            migrationBuilder.CreateIndex(
                name: "ux_rental_tenant_documents_tenant_id_side",
                schema: "rental",
                table: "tenant_documents",
                columns: new[] { "tenant_id", "side" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rental_tenants_property_id",
                schema: "rental",
                table: "tenants",
                column: "property_id");

            migrationBuilder.AddForeignKey(
                name: "fk_rental_fund_entries_lease_id",
                schema: "rental",
                table: "fund_entries",
                column: "lease_id",
                principalSchema: "rental",
                principalTable: "leases",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rental_fund_entries_lease_id",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.DropTable(
                name: "lease_occupants",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "lease_service_fees",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "meter_readings",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "tenant_documents",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "leases",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "tenants",
                schema: "rental");

            migrationBuilder.DropIndex(
                name: "ix_rental_fund_entries_lease_id",
                schema: "rental",
                table: "fund_entries");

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

            migrationBuilder.DropColumn(
                name: "lease_id",
                schema: "rental",
                table: "fund_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_direction_matches_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "(kind = 'EXPENSE' AND direction = 'OUT') OR (kind = 'OTHER_IN' AND direction = 'IN') OR kind = 'FUND_TRANSFER'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rental_fund_entries_kind",
                schema: "rental",
                table: "fund_entries",
                sql: "kind IN ('EXPENSE', 'OTHER_IN', 'FUND_TRANSFER')");
        }
    }
}
