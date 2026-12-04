using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppManagers.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRuleChecksAndDateIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_orders_cancellation",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "ix_fund_entries_fund_id",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ux_fund_entries_code_direction",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ux_fund_entries_idempotency_key_direction",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_fund_entries_links_match_kind",
                table: "fund_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_cost_prices",
                table: "stock_movements",
                sql: "unit_cost_price >= 0 AND cost_price_after >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_quantity_sign_matches_kind",
                table: "stock_movements",
                sql: "(kind IN ('SALE', 'PURCHASE_CANCELLED') AND quantity < 0) OR (kind = 'SALE_CANCELLED' AND quantity > 0) OR (kind = 'PURCHASE' AND quantity >= 0) OR kind IN ('STOCKTAKE', 'OPENING')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_documents_stocktake_has_no_amount",
                table: "stock_documents",
                sql: "kind <> 'STOCKTAKE' OR total_amount = 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_cost_price",
                table: "products",
                sql: "cost_price >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_pending_orders_amounts",
                table: "pending_orders",
                sql: "amount_kept >= 0 AND server_amount_due >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_pending_orders_discarded_has_note",
                table: "pending_orders",
                sql: "status <> 'DISCARDED' OR note IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_orders_cancelled_at",
                table: "orders",
                column: "cancelled_at",
                filter: "cancelled_at IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_orders_completed_at",
                table: "orders",
                column: "completed_at");

            migrationBuilder.AddCheckConstraint(
                name: "ck_orders_amount_due_matches_lines",
                table: "orders",
                sql: "invoice_code IS NULL OR amount_due = total_line_amount - order_discount_amount");

            migrationBuilder.AddCheckConstraint(
                name: "ck_orders_cancellation",
                table: "orders",
                sql: "(status = 'CANCELLED') = (cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL) AND (status <> 'CANCELLED' OR invoice_code IS NULL OR cancel_reason IS NOT NULL) AND (status = 'CANCELLED' OR cancel_reason IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_orders_change_within_cash",
                table: "orders",
                sql: "change_amount <= cash_received");

            migrationBuilder.AddCheckConstraint(
                name: "ck_orders_debt_within_amount_due",
                table: "orders",
                sql: "debt_amount <= amount_due");

            migrationBuilder.AddCheckConstraint(
                name: "ck_orders_draft_has_no_money",
                table: "orders",
                sql: "status <> 'DRAFT' OR (cash_received = 0 AND change_amount = 0 AND debt_amount = 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_orders_no_discount_type_no_discount",
                table: "orders",
                sql: "order_discount_type IS NOT NULL OR order_discount_amount = 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_order_lines_no_discount_keeps_price",
                table: "order_lines",
                sql: "discount_type IS NOT NULL OR discounted_price = unit_price");

            migrationBuilder.AddCheckConstraint(
                name: "ck_order_lines_unit_cost_price",
                table: "order_lines",
                sql: "unit_cost_price >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_fund_entries_fund_id_occurred_at",
                table: "fund_entries",
                columns: new[] { "fund_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_code",
                table: "fund_entries",
                column: "code",
                unique: true,
                filter: "kind <> 'FUND_TRANSFER'");

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_code_direction_transfer",
                table: "fund_entries",
                columns: new[] { "code", "direction" },
                unique: true,
                filter: "kind = 'FUND_TRANSFER'");

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_idempotency_key",
                table: "fund_entries",
                column: "idempotency_key",
                unique: true,
                filter: "kind <> 'FUND_TRANSFER'");

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_idempotency_key_direction_transfer",
                table: "fund_entries",
                columns: new[] { "idempotency_key", "direction" },
                unique: true,
                filter: "kind = 'FUND_TRANSFER'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_fund_entries_links_match_kind",
                table: "fund_entries",
                sql: "(kind = 'SALE' AND direction = 'IN' AND order_id IS NOT NULL AND payment_id IS NOT NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind = 'REFUND' AND direction = 'OUT' AND order_id IS NOT NULL AND (payment_id IS NULL) <> (debt_allocation_id IS NULL) AND debt_receipt_id IS NULL AND stock_document_id IS NULL) OR (kind = 'DEBT_COLLECTION' AND direction = 'IN' AND debt_receipt_id IS NOT NULL AND order_id IS NULL AND payment_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind = 'STOCK_PURCHASE' AND direction = 'OUT' AND stock_document_id IS NOT NULL AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL) OR (kind = 'OTHER_IN' AND direction = 'IN' AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind = 'OTHER_OUT' AND direction = 'OUT' AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind = 'FUND_TRANSFER' AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_fund_entries_manual_has_idempotency_key",
                table: "fund_entries",
                sql: "NOT (kind IN ('OTHER_OUT', 'FUND_TRANSFER') OR (kind = 'OTHER_IN' AND order_id IS NULL)) OR idempotency_key IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_debt_receipts_change",
                table: "debt_receipts",
                sql: "change_amount <= cash_received AND (change_amount = 0 OR amount = cash_received - change_amount)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_cost_prices",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_quantity_sign_matches_kind",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_documents_stocktake_has_no_amount",
                table: "stock_documents");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_cost_price",
                table: "products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_pending_orders_amounts",
                table: "pending_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_pending_orders_discarded_has_note",
                table: "pending_orders");

            migrationBuilder.DropIndex(
                name: "ix_orders_cancelled_at",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "ix_orders_completed_at",
                table: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_orders_amount_due_matches_lines",
                table: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_orders_cancellation",
                table: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_orders_change_within_cash",
                table: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_orders_debt_within_amount_due",
                table: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_orders_draft_has_no_money",
                table: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_orders_no_discount_type_no_discount",
                table: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_order_lines_no_discount_keeps_price",
                table: "order_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_order_lines_unit_cost_price",
                table: "order_lines");

            migrationBuilder.DropIndex(
                name: "ix_fund_entries_fund_id_occurred_at",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ux_fund_entries_code",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ux_fund_entries_code_direction_transfer",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ux_fund_entries_idempotency_key",
                table: "fund_entries");

            migrationBuilder.DropIndex(
                name: "ux_fund_entries_idempotency_key_direction_transfer",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_fund_entries_links_match_kind",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_fund_entries_manual_has_idempotency_key",
                table: "fund_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_debt_receipts_change",
                table: "debt_receipts");

            migrationBuilder.AddCheckConstraint(
                name: "ck_orders_cancellation",
                table: "orders",
                sql: "(status = 'CANCELLED') = (cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL) AND (status <> 'CANCELLED' OR invoice_code IS NULL OR cancel_reason IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_fund_entries_fund_id",
                table: "fund_entries",
                column: "fund_id");

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_code_direction",
                table: "fund_entries",
                columns: new[] { "code", "direction" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_fund_entries_idempotency_key_direction",
                table: "fund_entries",
                columns: new[] { "idempotency_key", "direction" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_fund_entries_links_match_kind",
                table: "fund_entries",
                sql: "(kind = 'SALE' AND direction = 'IN' AND order_id IS NOT NULL AND payment_id IS NOT NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind = 'REFUND' AND direction = 'OUT' AND order_id IS NOT NULL AND (payment_id IS NULL) <> (debt_allocation_id IS NULL) AND debt_receipt_id IS NULL AND stock_document_id IS NULL) OR (kind = 'DEBT_COLLECTION' AND direction = 'IN' AND debt_receipt_id IS NOT NULL AND order_id IS NULL AND payment_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind = 'STOCK_PURCHASE' AND direction = 'OUT' AND stock_document_id IS NOT NULL AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL) OR (kind = 'OTHER_IN' AND direction = 'IN' AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL) OR (kind IN ('OTHER_OUT', 'FUND_TRANSFER') AND (kind = 'FUND_TRANSFER' OR direction = 'OUT') AND order_id IS NULL AND payment_id IS NULL AND debt_receipt_id IS NULL AND debt_allocation_id IS NULL AND stock_document_id IS NULL)");
        }
    }
}
