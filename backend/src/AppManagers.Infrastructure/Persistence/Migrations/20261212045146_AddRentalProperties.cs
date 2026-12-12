using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalProperties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rental");

            migrationBuilder.CreateTable(
                name: "properties",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    electricity_price = table.Column<long>(type: "bigint", nullable: false),
                    water_pricing = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    water_price = table.Column<long>(type: "bigint", nullable: false),
                    billing_day = table.Column<int>(type: "integer", nullable: true),
                    under_maintenance_since = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_properties", x => x.id);
                    table.CheckConstraint("ck_rental_properties_billing_day", "billing_day IS NULL OR billing_day BETWEEN 1 AND 28");
                    table.CheckConstraint("ck_rental_properties_code", "code ~ '^[A-Z]{2,4}$'");
                    table.CheckConstraint("ck_rental_properties_prices", "electricity_price BETWEEN 0 AND 999999999 AND water_price BETWEEN 0 AND 999999999");
                    table.CheckConstraint("ck_rental_properties_water_pricing", "water_pricing IN ('PER_CUBIC_METER', 'PER_PERSON', 'PER_ROOM')");
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entity_id = table.Column<long>(type: "bigint", nullable: false),
                    old_values = table.Column<string>(type: "jsonb", nullable: true),
                    new_values = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "fk_rental_audit_logs_property_id",
                        column: x => x.property_id,
                        principalSchema: "rental",
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_audit_logs_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "funds",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    opening_balance = table.Column<long>(type: "bigint", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_funds", x => x.id);
                    table.CheckConstraint("ck_rental_funds_kind", "kind IN ('CASH', 'BANK_ACCOUNT')");
                    table.ForeignKey(
                        name: "fk_rental_funds_property_id",
                        column: x => x.property_id,
                        principalSchema: "rental",
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "property_managers",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    property_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_property_managers", x => x.id);
                    table.ForeignKey(
                        name: "fk_rental_property_managers_property_id",
                        column: x => x.property_id,
                        principalSchema: "rental",
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rental_property_managers_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rooms",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    rent = table.Column<long>(type: "bigint", nullable: false),
                    max_occupants = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_rooms", x => x.id);
                    table.CheckConstraint("ck_rental_rooms_max_occupants", "max_occupants BETWEEN 1 AND 99");
                    table.CheckConstraint("ck_rental_rooms_rent", "rent BETWEEN 0 AND 999999999");
                    table.CheckConstraint("ck_rental_rooms_status", "status IN ('VACANT', 'OCCUPIED', 'UNDER_REPAIR')");
                    table.ForeignKey(
                        name: "fk_rental_rooms_property_id",
                        column: x => x.property_id,
                        principalSchema: "rental",
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "service_fees",
                schema: "rental",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    basis = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    unit_price = table.Column<long>(type: "bigint", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rental_service_fees", x => x.id);
                    table.CheckConstraint("ck_rental_service_fees_basis", "basis IN ('PER_ROOM', 'PER_PERSON', 'PER_VEHICLE')");
                    table.CheckConstraint("ck_rental_service_fees_unit_price", "unit_price BETWEEN 0 AND 999999999");
                    table.ForeignKey(
                        name: "fk_rental_service_fees_property_id",
                        column: x => x.property_id,
                        principalSchema: "rental",
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_rental_audit_logs_property_id_id",
                schema: "rental",
                table: "audit_logs",
                columns: new[] { "property_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_rental_audit_logs_user_id",
                schema: "rental",
                table: "audit_logs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_funds_property_id_cash",
                schema: "rental",
                table: "funds",
                column: "property_id",
                unique: true,
                filter: "kind = 'CASH'");

            migrationBuilder.CreateIndex(
                name: "ux_rental_properties_code",
                schema: "rental",
                table: "properties",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rental_property_managers_property_id",
                schema: "rental",
                table: "property_managers",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_property_managers_user_id",
                schema: "rental",
                table: "property_managers",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rental_rooms_property_id",
                schema: "rental",
                table: "rooms",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "ux_rental_rooms_code_property_id",
                schema: "rental",
                table: "rooms",
                columns: new[] { "code", "property_id" },
                unique: true)
                .Annotation("Relational:Collation", new[] { "case_insensitive" });

            migrationBuilder.CreateIndex(
                name: "ix_rental_service_fees_property_id",
                schema: "rental",
                table: "service_fees",
                column: "property_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "funds",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "property_managers",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "rooms",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "service_fees",
                schema: "rental");

            migrationBuilder.DropTable(
                name: "properties",
                schema: "rental");
        }
    }
}
