using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UnlinkPropertyTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // D52: các khu không liên quan nhau. Phiếu cũ từng chuyển giữa hai khu giữ nguyên tiền, mỗi khu tự giữ phiếu của mình
            migrationBuilder.Sql("""
                -- Phiếu đã xoá từ khu kia: tách thành lần xoá riêng của khu giữ phiếu, giữ nguyên hạn 30 ngày
                INSERT INTO rental.trash_entries (property_id, kind, entity_id, name, deleted_at, deleted_by_id, created_at, updated_at)
                SELECT fund.property_id, 'FUND_ENTRY', entry.id, entry.code, deletion.deleted_at, deletion.deleted_by_id, now(), now()
                FROM rental.fund_entries AS entry
                JOIN rental.funds AS fund ON fund.id = entry.fund_id
                JOIN rental.trash_entries AS deletion ON deletion.id = entry.trash_entry_id
                WHERE deletion.property_id <> fund.property_id;
                UPDATE rental.fund_entries AS entry SET trash_entry_id = own.id, updated_at = now()
                FROM rental.funds AS fund, rental.trash_entries AS deletion, rental.trash_entries AS own
                WHERE fund.id = entry.fund_id AND deletion.id = entry.trash_entry_id AND deletion.property_id <> fund.property_id
                    AND own.property_id = fund.property_id AND own.kind = 'FUND_ENTRY' AND own.entity_id = entry.id;

                UPDATE rental.fund_entries AS entry SET counterpart_entry_id = NULL, updated_at = now()
                FROM rental.funds AS fund, rental.fund_entries AS other, rental.funds AS other_fund
                WHERE fund.id = entry.fund_id AND other.id = entry.counterpart_entry_id AND other_fund.id = other.fund_id
                    AND other_fund.property_id <> fund.property_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không nối lại: app không còn chuyển tiền giữa hai khu
        }
    }
}
