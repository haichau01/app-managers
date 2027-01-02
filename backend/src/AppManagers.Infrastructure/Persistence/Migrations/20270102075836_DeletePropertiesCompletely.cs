using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DeletePropertiesCompletely : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PF25, D48: nhà trọ đã xoá mềm trước đây cũng xoá hẳn, nếu không thì bỏ cột là chúng hiện lại.
            // Phiếu chuyển quỹ ở nhà trọ khác giữ nguyên, chỉ bỏ nối. Nhật ký giữ nguyên
            migrationBuilder.Sql("""
                CREATE TEMP TABLE purged_rooms ON COMMIT DROP AS
                    SELECT id FROM rental.rooms WHERE property_id IN (SELECT id FROM rental.properties WHERE deleted_at IS NOT NULL);
                CREATE TEMP TABLE purged_funds ON COMMIT DROP AS
                    SELECT id FROM rental.funds WHERE property_id IN (SELECT id FROM rental.properties WHERE deleted_at IS NOT NULL);
                CREATE TEMP TABLE purged_tenants ON COMMIT DROP AS
                    SELECT id FROM rental.tenants WHERE property_id IN (SELECT id FROM rental.properties WHERE deleted_at IS NOT NULL);
                CREATE TEMP TABLE purged_leases ON COMMIT DROP AS
                    SELECT id FROM rental.leases WHERE room_id IN (SELECT id FROM purged_rooms);
                CREATE TEMP TABLE purged_bills ON COMMIT DROP AS
                    SELECT id FROM rental.bills WHERE lease_id IN (SELECT id FROM purged_leases);

                UPDATE rental.fund_entries SET counterpart_entry_id = NULL, updated_at = now()
                WHERE fund_id NOT IN (SELECT id FROM purged_funds)
                    AND counterpart_entry_id IN (SELECT id FROM rental.fund_entries WHERE fund_id IN (SELECT id FROM purged_funds));

                DELETE FROM rental.bill_allocations WHERE bill_id IN (SELECT id FROM purged_bills);
                DELETE FROM rental.bill_lines WHERE bill_id IN (SELECT id FROM purged_bills);
                DELETE FROM rental.bills WHERE id IN (SELECT id FROM purged_bills);
                DELETE FROM rental.deposit_deductions WHERE lease_id IN (SELECT id FROM purged_leases);
                DELETE FROM rental.fund_entries WHERE fund_id IN (SELECT id FROM purged_funds);
                DELETE FROM rental.meter_readings WHERE room_id IN (SELECT id FROM purged_rooms);
                DELETE FROM rental.lease_service_fees WHERE lease_id IN (SELECT id FROM purged_leases);
                DELETE FROM rental.lease_occupants WHERE lease_id IN (SELECT id FROM purged_leases);
                DELETE FROM rental.leases WHERE id IN (SELECT id FROM purged_leases);
                DELETE FROM rental.tenant_documents WHERE tenant_id IN (SELECT id FROM purged_tenants);
                DELETE FROM rental.tenants WHERE id IN (SELECT id FROM purged_tenants);
                DELETE FROM rental.service_fees WHERE property_id IN (SELECT id FROM rental.properties WHERE deleted_at IS NOT NULL);
                DELETE FROM rental.funds WHERE id IN (SELECT id FROM purged_funds);
                DELETE FROM rental.rooms WHERE id IN (SELECT id FROM purged_rooms);
                DELETE FROM rental.property_managers WHERE property_id IN (SELECT id FROM rental.properties WHERE deleted_at IS NOT NULL);
                DELETE FROM rental.properties WHERE deleted_at IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "rental",
                table: "properties");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "rental",
                table: "properties",
                type: "timestamp with time zone",
                nullable: true);
        }
    }
}
